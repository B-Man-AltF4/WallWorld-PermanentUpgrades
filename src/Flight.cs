// The early exit: the whole spider flies the path of the escape pod in the game's defeat animation. It jumps off the
// wall, tumbles away to the lower left, steadies itself, then its boosters fire and it rushes past the camera.
// All pictures and sounds are the game's own.
using System;
using System.Collections;
using System.Linq;
using System.Threading;
using HarmonyLib;
using UnityEngine;

namespace PermanentUpgrades
{
    internal static class Flight
    {
        private const float WindUp = 0.5f, Kick = 0.75f, Hover = 0.45f, Boost = 1f, After = 0.15f;
        private const float FarSize = 0.45f, NearSize = 9f; // how big the spider looks when far away and when it passes
        private const float Tumbled = 312f;                 // degrees: once around, ending nose up and to the right
        // From the middle of the screen, which is 20 units high.
        private static readonly Vector2 HoverAt = new Vector2(-9.5f, -4f), PassAt = new Vector2(6.5f, 3f);
        private static readonly int[] Leaving = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, Drifting = { 10 },
            Steadying = { 11, 12, 11, 13 }, Boosting = { 13, 12 };

        // The burst behind the pod, cut out of three frames of the defeat animation.
        private static readonly int[] BurstFrames = { 25, 26, 27 };
        private static readonly Rect[] BurstParts = { new Rect(8, 50, 102, 108), new Rect(0, 10, 200, 202), new Rect(0, 10, 256, 256) };

        internal static IEnumerator Play(Spider view, Action done)
        {
            Camera cam = Camera.main;
            if (Run.Camera != null) Run.Camera.EnablingMove = false;
            view.FinishMoving(true);

            SpriteRenderer body = view.GetComponentsInChildren<SpriteRenderer>(true).First(r => r.name == "View" && r.transform.parent == view.transform);
            Sprite now = body.sprite;
            Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
            Sprite[] jump = Enumerable.Range(0, 14).Select(i => Frame(all, "SpiderJumpAnimationTileset", i) ?? now).ToArray();
            Sprite[] burst = BurstFrames.Select((f, i) => Cut(Frame(all, "Spider_Death", f), BurstParts[i])).ToArray();
            SpriteRenderer spider = Picture("Escaping spider", body, 101), ring = Picture("Escape burst", body, 100);
            Vector2 centre = jump[10].bounds.center; // the frames don't turn around the middle of the spider by themselves
            CancellationTokenSource sound = new CancellationTokenSource();
            try
            {
                SpiderDescription sounds = (SpiderDescription)AccessTools.Field(typeof(Spider), "Description").GetValue(view);
                Vector2 start = (Vector2)body.transform.position + centre;
                Sound(sounds.DashUpPrepare, null);
                for (float t = 0f; t < 1f; t += Time.deltaTime / WindUp)
                {
                    if (!view || !cam) yield break;
                    Hide(view);
                    Place(spider, centre, start, 1f, 0f);
                    spider.sprite = jump[Leaving[Mathf.Min((int)(t * Leaving.Length), Leaving.Length - 1)]];
                    yield return null;
                }

                Sound((AudioClipContext)AccessTools.Field(typeof(Spider), "JumpStartSound").GetValue(view), null);
                for (float t = 0f; t < 1f; t += Time.deltaTime / Kick)
                {
                    if (!view || !cam) yield break;
                    Hide(view);
                    float zoom = cam.orthographicSize / 10f, u = 1f - (1f - t) * (1f - t);
                    Vector2 to = (Vector2)cam.transform.position + HoverAt * zoom, bend = new Vector2(to.x + 2f * zoom, start.y);
                    Vector2 at = Vector2.Lerp(Vector2.Lerp(start, bend, u), Vector2.Lerp(bend, to, u), u);
                    Place(spider, centre, at, Mathf.Lerp(1f, FarSize * zoom, u), Tumbled * u);
                    spider.sprite = Loop(jump, Drifting, 0f);
                    yield return null;
                }

                for (float t = 0f; t < 1f; t += Time.deltaTime / Hover)
                {
                    if (!view || !cam) yield break;
                    Hide(view);
                    float zoom = cam.orthographicSize / 10f;
                    float sway = Mathf.Sin(t * Mathf.PI);
                    Vector2 at = (Vector2)cam.transform.position + (HoverAt + Vector2.down * 0.35f * sway) * zoom;
                    Place(spider, centre, at, FarSize * zoom, Tumbled + 6f * sway);
                    spider.sprite = Loop(jump, Steadying, t * Hover);
                    yield return null;
                }

                Sound(sounds.DashUpLong, sound);
                // Straight at the camera: size and distance from the middle both grow as it gets nearer.
                Vector2 far = HoverAt / FarSize;
                for (float t = 0f; t < 1f; t += Time.deltaTime / Boost)
                {
                    if (!view || !cam) yield break;
                    Hide(view);
                    float zoom = cam.orthographicSize / 10f, u = Mathf.Pow(t, 1.5f);
                    float size = FarSize * Mathf.Pow(NearSize / FarSize, u);
                    Vector2 middle = cam.transform.position;
                    Vector2 at = middle + (far * Mathf.Pow(1f - u, 3f) + PassAt * Mathf.Pow(u, 6f)) * size * zoom;
                    Place(spider, centre, at, size * zoom, Tumbled);
                    spider.sprite = Loop(jump, Boosting, t * Boost);

                    int step = (int)(t * Boost * 14f);
                    ring.sprite = step < 4 ? burst[Mathf.Min(step, 2)] : null;
                    ring.color = new Color(1f, 1f, 1f, step < 3 ? 1f : 0.5f);
                    ring.transform.position = middle + (HoverAt - (Vector2)(Quaternion.Euler(0f, 0f, Tumbled) * Vector3.up) * 2.6f + new Vector2(-0.8f, 0.5f)) * zoom;
                    ring.transform.localScale = Vector3.one * (step < 3 ? 1f : 1.12f) * zoom;
                    yield return null;
                }
                spider.enabled = ring.enabled = false;
                for (float t = 0f; t < After; t += Time.deltaTime)
                {
                    if (!view) yield break;
                    Hide(view);
                    yield return null;
                }
                done();
            }
            finally
            {
                sound.Cancel();
                foreach (Sprite s in burst) if (s) UnityEngine.Object.Destroy(s);
                if (spider) UnityEngine.Object.Destroy(spider.gameObject);
                if (ring) UnityEngine.Object.Destroy(ring.gameObject);
            }
        }

        // The spider on the wall and everything attached to it: drones, bombs and so on.
        private static void Hide(Spider view)
        {
            foreach (Renderer r in view.GetComponentsInChildren<Renderer>()) r.forceRenderingOff = true;
        }

        // Puts the middle of the spider at a point.
        private static void Place(SpriteRenderer spider, Vector2 centre, Vector2 at, float size, float angle)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, angle);
            spider.transform.localScale = new Vector3(size, size, 1f);
            spider.transform.rotation = turn;
            spider.transform.position = at - (Vector2)(turn * centre) * size;
        }

        private static Sprite Loop(Sprite[] frames, int[] order, float seconds)
        {
            return frames[order[(int)(seconds * 15f) % order.Length]];
        }

        private static Sprite Frame(Sprite[] all, string sheet, int number)
        {
            Sprite s = all.FirstOrDefault(x => x.texture && x.texture.name == sheet && x.name.EndsWith("_" + number));
            return s ? s : null;
        }

        // Measured from the lower left corner of the frame.
        private static Sprite Cut(Sprite frame, Rect part)
        {
            if (!frame) return null;
            part.position += frame.rect.position;
            return Sprite.Create(frame.texture, part, new Vector2(0.5f, 0.5f), frame.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        private static SpriteRenderer Picture(string name, SpriteRenderer like, int order)
        {
            GameObject g = new GameObject(name);
            g.layer = like.gameObject.layer;
            SpriteRenderer r = g.AddComponent<SpriteRenderer>();
            r.sharedMaterial = like.sharedMaterial;
            r.sortingLayerID = like.sortingLayerID;
            r.sortingOrder = order;
            return r;
        }

        private static void Sound(AudioClipContext clip, CancellationTokenSource stop)
        {
            if (clip != null && clip.Clip) AdvancedAudioManager.Play(clip, default(AudioContext), stop != null, stop);
        }
    }
}
