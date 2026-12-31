// A row of keys at the bottom of the screen that looks like the game's own control hints.
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PermanentUpgrades
{
    internal abstract class HudRow
    {
        // In the game's own layout units.
        protected const float KeyHeight = 36.6f, Gap = 5f;

        private readonly Transform canvas;
        private readonly Vector2 place; // left edge and middle, as fractions of the game picture's height
        private GameObject root;
        private RectTransform game;
        private Rect picture;
        private float nextTry;
        protected float unit;
        protected InputsStateUI hints;

        protected HudRow(Transform canvas, Vector2 place)
        {
            this.canvas = canvas;
            this.place = place;
        }

        internal bool Visible { get { return root; } }

        internal void Hide()
        {
            if (root) Object.Destroy(root);
            root = null;
        }

        protected abstract void Fill();

        protected void Show(bool active)
        {
            if (root && !Measure()) Hide(); // the window size changed
            if (!root && Time.unscaledTime >= nextTry)
            {
                nextTry = Time.unscaledTime + 1f;
                Build();
            }
            if (root) root.GetComponent<CanvasGroup>().alpha = active ? 1f : 0.45f;
        }

        // Draws again at once instead of waiting for the next try.
        protected void Again()
        {
            Hide();
            nextTry = 0f;
        }

        private void Build()
        {
            hints = Resources.FindObjectsOfTypeAll<InputsStateUI>().FirstOrDefault(u => u.gameObject.scene.IsValid());
            if (!hints) return;
            game = (RectTransform)hints.transform;
            Measure();
            root = new GameObject(GetType().Name, typeof(RectTransform), typeof(CanvasGroup));
            RectTransform r = (RectTransform)root.transform;
            r.SetParent(canvas, false);
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.sizeDelta = Vector2.zero;
            r.anchoredPosition = picture.position + place * picture.height;
            r.localScale = Vector3.one * unit;
            Fill();
        }

        protected Sprite KeyIcon(KeyCode key)
        {
            InputIconSpriteData icons = Field<InputIconSpriteData>(hints, "InputIconKeyboardAndMouse");
            return icons.Sprites.Where(s => s.Value && Keys.FromPath(s.Key).Contains(key)).Select(s => s.Value).FirstOrDefault();
        }

        protected static T Field<T>(object from, string name) where T : class { return AccessTools.Field(from.GetType(), name).GetValue(from) as T; }

        // Where the game draws (it adds bars when the screen isn't 16:9) and how large its layout units are.
        // Returns false if that is no longer what it was.
        private bool Measure()
        {
            if (!game) return false;
            Canvas c = game.GetComponentInParent<Canvas>().rootCanvas;
            Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
            Rect area = cam ? cam.pixelRect : new Rect(0f, 0f, Screen.width, Screen.height);
            Vector3[] corners = new Vector3[4];
            game.GetWorldCorners(corners);
            float size = (RectTransformUtility.WorldToScreenPoint(cam, corners[1]).y - RectTransformUtility.WorldToScreenPoint(cam, corners[0]).y) / game.rect.height;
            if (!(size > 0.1f && size < 10f)) size = area.height / 1080f;
            bool same = area == picture && Mathf.Abs(size - unit) < 0.01f;
            picture = area;
            unit = size;
            return same;
        }

        protected Image Add(string name, Sprite sprite, float x, float width, float height)
        {
            Image i = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            i.sprite = sprite;
            i.raycastTarget = false;
            Put(i.rectTransform, x, width, height);
            return i;
        }

        protected float AddText(TextMeshProUGUI sample, string text, float x)
        {
            TextMeshProUGUI t = new GameObject(sample.name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            t.font = sample.font;
            t.fontSharedMaterial = sample.fontSharedMaterial;
            t.fontSize = sample.fontSize;
            t.fontStyle = sample.fontStyle;
            t.characterSpacing = sample.characterSpacing;
            t.color = sample.color;
            t.raycastTarget = false;
            t.enableWordWrapping = false;
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.text = text;
            float width = t.GetPreferredValues(text).x;
            Put(t.rectTransform, x, width, KeyHeight);
            return width;
        }

        private void Put(RectTransform r, float x, float width, float height)
        {
            r.SetParent(root.transform, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(x, 0f);
            r.sizeDelta = new Vector2(width, height);
            r.localScale = Vector3.one;
        }
    }
}
