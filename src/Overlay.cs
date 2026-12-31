// Shows messages, the key hint and the reworded end screen.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PermanentUpgrades
{
    // A line of text on a dark box, in whichever font the game is showing.
    internal class Box
    {
        private readonly GameObject panel;
        private readonly TextMeshProUGUI label;

        internal Box(Transform canvas, Vector2 corner)
        {
            panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            RectTransform r = (RectTransform)panel.transform;
            r.anchorMin = r.anchorMax = r.pivot = corner;
            Image back = panel.GetComponent<Image>();
            back.color = new Color(0.13f, 0.1f, 0.11f, 0.92f);
            back.raycastTarget = false;
            GameObject text = new GameObject("Text", typeof(RectTransform));
            text.transform.SetParent(panel.transform, false);
            label = text.AddComponent<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
            panel.SetActive(false);
        }

        internal bool Visible { get { return panel.activeSelf; } }

        internal void Hide() { if (panel.activeSelf) panel.SetActive(false); }

        // Position and font size are fractions of the screen height.
        internal void Show(string text, Color color, float fontSize, Vector2 position)
        {
            if (!panel.activeSelf || !label.font) BorrowFont();
            label.color = color;
            label.fontSize = Mathf.Max(12f, Screen.height * fontSize);
            label.text = text;
            RectTransform r = (RectTransform)panel.transform;
            r.sizeDelta = label.GetPreferredValues(text) + new Vector2(label.fontSize * 1.6f, label.fontSize);
            r.anchoredPosition = position * Screen.height;
            panel.SetActive(true);
        }

        private void BorrowFont()
        {
            const string needed = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789[]:.,'";
            TextMeshProUGUI sample = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>()
                .FirstOrDefault(t => t.transform.root != label.transform.root && t.isActiveAndEnabled && t.font && t.font.HasCharacters(needed));
            if (sample) label.font = sample.font;
        }
    }

    internal class Overlay : MonoBehaviour
    {
        internal static readonly Color Yellow = new Color(1f, 0.9f, 0.42f), Red = new Color(1f, 0.42f, 0.35f), Grey = new Color(0.62f, 0.6f, 0.6f);
        private static string message;
        private static float hideAt, lastCouldLeave = -10f;
        internal static Overlay instance;
        private Box main;
        private Hint hint;
        private WeaponBar weapons;
        private DeathScreenWindow endScreen;
        private TextMeshProUGUI[] endTexts;

        private void Awake()
        {
            instance = this;
            GameObject root = new GameObject("Canvas", typeof(Canvas)) { hideFlags = HideFlags.HideAndDontSave };
            root.transform.SetParent(transform, false);
            Canvas c = root.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 32000;
            main = new Box(root.transform, new Vector2(0.5f, 1f));
            hint = new Hint(root.transform);
            weapons = new WeaponBar(root.transform);
        }

        internal void HideHints()
        {
            hint.Hide();
            weapons.Hide();
        }

        internal static void Clear() { hideAt = 0f; }

        internal static void Show(string text, float seconds) { Show(text, seconds, Yellow); }

        internal static void Show(string text, float seconds, Color color)
        {
            message = text;
            hideAt = Time.unscaledTime + seconds;
            try { instance.main.Show(text, color, 1f / 30f, new Vector2(0f, -0.13f)); }
            catch (Exception e) { Plugin.Log.LogError("Could not show message: " + e); }
        }

        // The game's end screen says "You lost"; after leaving early that would be wrong.
        internal static void EndScreenOpened(DeathScreenWindow w)
        {
            instance.endScreen = w;
            instance.endTexts = w.GetComponentsInChildren<TextMeshProUGUI>(true)
                .Where(t => !t.GetComponentInParent<Button>(true))
                .OrderByDescending(t => t.transform.position.y).ToArray();
        }

        private void RewriteEndScreen()
        {
            if (endTexts.Length > 0 && endTexts[0]) endTexts[0].text = "You left early";
            if (endTexts.Length > 1 && endTexts[1]) endTexts[1].text = "Upgrades kept: " + Run.Count();
        }

        private void LateUpdate()
        {
            if (main.Visible && Time.unscaledTime > hideAt) main.Hide();
            if (Run.LeftEarly && endScreen) RewriteEndScreen();
        }

        private void Update()
        {
            try
            {
                Escape.Update();
                WeaponKeys.Update();
                UpdateHints();
            }
            catch (Exception e)
            {
                Escape.Holding = false;
                Plugin.Log.LogError(e);
            }
        }

        // On screen all run. Faded while out mining.
        private void UpdateHints()
        {
            if (Escape.CanStart()) lastCouldLeave = Time.unscaledTime;
            bool show = Plugin.ShowHint.Value && Run.InPlay() && Time.unscaledTime - lastCouldLeave < 1f;
            if (show && Plugin.LeaveKey.Value != KeyCode.None) hint.Show(Plugin.LeaveKey.Value, Escape.InPosition());
            else hint.Hide();
            List<KeyValuePair<KeyCode, TurretDescription>> owned = show ? WeaponKeys.Owned() : null;
            if (owned != null && owned.Count > 0) weapons.Show(owned, WeaponKeys.Selected(), Run.Turrets.State);
            else weapons.Hide();
        }
    }

    [HarmonyPatch(typeof(DeathScreenWindow), "OnEnable")]
    internal static class EndScreenPatch
    {
        private static void Postfix(DeathScreenWindow __instance)
        {
            try { Overlay.EndScreenOpened(__instance); }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
