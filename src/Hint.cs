// The "Leave early" hint, built from the game's own key icon, text and spider art so it matches its other control hints.
using System;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PermanentUpgrades
{
    // Goes away together with the game's own hints, before their font is unloaded.
    [HarmonyPatch(typeof(InputsStateUI), "OnDestroy")]
    internal static class HintsClosedPatch
    {
        private static void Prefix() { Overlay.instance.HideHints(); }
    }

    internal class Hint : HudRow
    {
        private const float SpiderHeight = 64f;
        private static readonly Color Outline = new Color32(235, 215, 90, 255); // the edge of the key icons
        private KeyCode key;
        private Texture2D spider;

        // Right of the weapon slot, in line with it.
        internal Hint(Transform canvas) : base(canvas, new Vector2(0.205f, 0.0375f)) { }

        internal void Show(KeyCode key, bool active)
        {
            this.key = key;
            Show(active);
        }

        protected override void Fill()
        {
            InputsStateButtonUI sample = hints.GetComponentInChildren<InputsStateButtonUI>(true);
            if (!sample) sample = Field<InputsStateButtonUI>(hints, "PrefabInputs");
            float x = 0f;
            Sprite icon = KeyIcon(key);
            if (icon) x = Add("Key", icon, x, KeyHeight * icon.rect.width / icon.rect.height, KeyHeight).rectTransform.offsetMax.x + Gap;
            string text = icon ? "Leave early" : "[" + Keys.Name(key) + "] Leave early"; // a few keys have no icon
            float width = Mathf.Max(AddText(Field<TextMeshProUGUI>(sample, "TextOutlined"), text, x), AddText(Field<TextMeshProUGUI>(sample, "Text"), text, x));
            int height = Mathf.RoundToInt(SpiderHeight * unit);
            if (!spider || spider.height != height)
            {
                if (spider) UnityEngine.Object.Destroy(spider);
                spider = SpiderPicture(height);
            }
            if (!spider) return;
            Sprite boosting = Sprite.Create(spider, new Rect(0f, 0f, spider.width, spider.height), Vector2.one / 2f);
            Add("Spider", boosting, x + width + Gap * 2f, spider.width / unit, spider.height / unit);
        }

        // The spider boosting upwards, from the game's own dash animation: averaged down to icon size, with an outline.
        private static Texture2D SpiderPicture(int height)
        {
            Sprite frame = Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s => s.name == "Dash_Up_Animation_Tileset_12" && s.texture);
            if (!frame) return null;
            Rect from = frame.rect;
            int fw = (int)from.width, fh = (int)from.height;
            RenderTexture small = RenderTexture.GetTemporary(fw, fh, 0, RenderTextureFormat.ARGB32), before = RenderTexture.active;
            Texture2D full = new Texture2D(fw, fh, TextureFormat.RGBA32, false);
            Vector2 size = new Vector2(frame.texture.width, frame.texture.height);
            Graphics.Blit(frame.texture, small, from.size / size, from.position / size);
            RenderTexture.active = small;
            full.ReadPixels(new Rect(0f, 0f, fw, fh), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            Color32[] source = full.GetPixels32();
            UnityEngine.Object.Destroy(full);

            // Only the part of the frame that holds the spider.
            int left = fw, right = -1, bottom = fh, top = -1;
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i].a < 128) continue;
                left = Math.Min(left, i % fw); right = Math.Max(right, i % fw);
                bottom = Math.Min(bottom, i / fw); top = Math.Max(top, i / fw);
            }
            if (right < 0) return null;

            int edge = Mathf.Max(1, Mathf.RoundToInt(height / 40f));
            int inner = height - 2 * edge;
            float step = (top - bottom + 1) / (float)inner;
            int width = Mathf.CeilToInt((right - left + 1) / step) + 2 * edge;
            Color[] picture = new Color[width * height];
            for (int y = 0; y < inner; y++)
                for (int x = 0; x < width - 2 * edge; x++)
                {
                    Vector4 sum = Vector4.zero;
                    int count = 0;
                    for (int sy = bottom + (int)(y * step); sy < bottom + (int)((y + 1) * step); sy++)
                        for (int sx = left + (int)(x * step); sx < left + (int)((x + 1) * step); sx++)
                        {
                            count++;
                            if (sx > right || sy > top) continue;
                            Color c = source[sy * fw + sx];
                            sum += new Vector4(c.r, c.g, c.b, 1f) * c.a;
                        }
                    if (count > 0 && sum.w >= count * 0.4f) picture[(y + edge) * width + x + edge] = new Color(sum.x / sum.w, sum.y / sum.w, sum.z / sum.w, 1f);
                }

            Color[] outlined = (Color[])picture.Clone();
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (picture[y * width + x].a > 0f) continue;
                    for (int d = 1; d <= edge; d++)
                        if (x >= d && picture[y * width + x - d].a > 0f || x + d < width && picture[y * width + x + d].a > 0f
                            || y >= d && picture[(y - d) * width + x].a > 0f || y + d < height && picture[(y + d) * width + x].a > 0f)
                            outlined[y * width + x] = Outline;
                }
            Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
            result.SetPixels(outlined);
            result.Apply();
            return result;
        }
    }
}
