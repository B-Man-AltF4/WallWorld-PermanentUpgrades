// The "Mod settings" button on the title screen and in the hub, and the panel it opens.
// Every change is written to the config file straight away.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PermanentUpgrades
{
    // Adds the button by copying one of the game's own, so it looks and sounds the same.
    [HarmonyPatch(typeof(Window), "OnOpen")]
    internal static class MenuButtonPatch
    {
        private const string Name = "ModSettings";

        private static void Postfix(Window __instance)
        {
            try
            {
                if (__instance.ID == "room") Add(__instance, "Settings", false);
                else if (__instance.ID == "profileChoose") Add(__instance, "ExitButton", true);
            }
            catch (Exception e) { Plugin.Log.LogError("Could not add the menu button: " + e); }
        }

        private static void Add(Window window, string original, bool title)
        {
            Button[] buttons = window.GetComponentsInChildren<Button>(true);
            if (buttons.Any(b => b.name == Name)) return;
            Button source = buttons.FirstOrDefault(b => b.name == original);
            if (!source) return;
            GameObject copy = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
            copy.name = Name;
            // Remove what the original did (open the options, quit the game) and its translated text.
            foreach (Windows.Components.AbstractButtonView action in copy.GetComponents<Windows.Components.AbstractButtonView>())
                UnityEngine.Object.DestroyImmediate(action);
            foreach (LocalizedTextMeshProUGUI t in copy.GetComponentsInChildren<LocalizedTextMeshProUGUI>(true))
                UnityEngine.Object.DestroyImmediate(t);
            TextMeshProUGUI label = copy.GetComponentInChildren<TextMeshProUGUI>(true);
            label.text = "Mod settings";
            copy.GetComponent<Button>().onClick.AddListener(() => { if (window.IsFocus) Menu.Open(window, label.font); });
            copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
            if (!title) return;
            RectTransform from = (RectTransform)source.transform, to = (RectTransform)copy.transform;
            to.sizeDelta = new Vector2(from.sizeDelta.x * 1.75f, from.sizeDelta.y);
            to.anchoredPosition = from.anchoredPosition - new Vector2(from.sizeDelta.x + 20f, 0f);
        }
    }

    internal class Clickable : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler
    {
        internal Action Click, Enter;
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left && Click != null) Click(); }
        public void OnPointerEnter(PointerEventData e) { if (Enter != null) Enter(); }
    }

    internal class Menu : MonoBehaviour
    {
        private class Row
        {
            internal string Help;
            internal Func<string> Value;
            internal Action<int> Step; // null: the row is the leave key
            internal TextMeshProUGUI Text;
            internal Image Frame;
        }

        internal static Menu Current;
        private static readonly Color Pink = new Color(0.67f, 0.42f, 0.53f), Purple = new Color(0.22f, 0.13f, 0.28f), Lilac = new Color(0.82f, 0.72f, 0.86f);
        private readonly List<Row> rows = new List<Row>();
        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly List<GamepadSelectableGroup> silenced = new List<GamepadSelectableGroup>();
        private Window owner;
        private EventSystem events;
        private bool navigation;
        private RectTransform panel;
        private TextMeshProUGUI help;
        private TMP_FontAsset font;
        private HashSet<KeyCode> used;
        private const int LeftRows = 10;
        private int selected;
        private bool listening, closing;

        internal static void Open(Window owner, TMP_FontAsset font)
        {
            if (Current) return;
            GameObject root = new GameObject("PermanentUpgradesMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(Overlay.instance.transform, false);
            Canvas c = root.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 31000;
            CanvasScaler s = root.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(640f, 360f);
            s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Current = root.AddComponent<Menu>();
            Current.owner = owner;
            Current.font = font;
            Current.Build();
            // The window behind must not react to keys or the controller meanwhile.
            owner.IsFocus = false;
            Current.events = EventSystem.current;
            if (Current.events)
            {
                Current.events.SetSelectedGameObject(null);
                Current.navigation = Current.events.sendNavigationEvents;
                Current.events.sendNavigationEvents = false;
            }
            foreach (GamepadSelectableGroup g in owner.GetComponentsInChildren<GamepadSelectableGroup>())
            {
                if (!g.enabled) continue;
                g.enabled = false;
                Current.silenced.Add(g);
            }
        }

        private void Close()
        {
            if (closing) return;
            closing = true;
            GetComponent<Canvas>().enabled = false;
            AdvancedAudioManager.PlayButtonUI();
            Destroy(gameObject, 0.1f); // a moment later, so the same key press doesn't also reach the window behind
        }

        private void OnDestroy()
        {
            Current = null;
            if (events) events.sendNavigationEvents = navigation;
            if (!owner) return;
            owner.IsFocus = true;
            foreach (GamepadSelectableGroup g in silenced) if (g) g.enabled = true;
        }

        // ---- Settings ----

        private void Add(string label, string text, Func<string> value, Action<int> step)
        {
            Row row = new Row { Help = text, Value = value, Step = step };
            int index = rows.Count;
            float x = index < LeftRows ? 16f : 270f, y = -48f - 20.4f * (index < LeftRows ? index : index - LeftRows);
            row.Frame = Box("Row", panel, "test_frame", new Color(0f, 0f, 0f, 0f), x - 6f, y + 1f, 250f, 21f);
            row.Frame.raycastTarget = true;
            On(row.Frame, () => { Select(index); if (step == null) Listen(); }, () => { if (!listening) Select(index); });
            Label(label, row.Frame.transform, 7f, 0f, 124f, 21f, 6f, Lilac, TextAlignmentOptions.MidlineLeft);
            Image box = Box("Value", row.Frame.transform, "exit_button_back_white", Purple, 144f, -1.5f, 88f, 18f);
            Box("Outline", box.transform, "checkbox_frame", Color.white, 0f, 0f, 88f, 18f);
            row.Text = Label("", box.transform, 0f, 0f, 88f, 18f, 6f, Overlay.Yellow, TextAlignmentOptions.Midline);
            box.raycastTarget = true;
            On(box, () => { Select(index); Activate(1); }, () => { if (!listening) Select(index); });
            if (step != null)
            {
                Arrow(row.Frame.transform, "pointer_left", 133f, index, -1);
                Arrow(row.Frame.transform, "pointer_right", 236f, index, 1);
            }
            rows.Add(row);
            row.Text.text = value();
        }

        private void AddSwitch(string label, ConfigEntry<bool> e, string on = "On", string off = "Off")
        {
            Add(label, e.Description.Description, () => e.Value ? on : off, d => e.Value = !e.Value);
        }

        private void AddMultiplier(string label, ConfigEntry<int> e)
        {
            Add(label, e.Description.Description, () => e.Value + "x", d => e.Value = (e.Value - 1 + d + 4) % 4 + 1);
        }

        private void AddSettings()
        {
            Add("Leave key", "Click, then press the key you want. Keys the game uses are refused.", () => Keys.Name(Plugin.LeaveKey.Value), null);
            Add("Hold time", "How long to hold the key before the spider escapes.", () => Plugin.HoldSeconds.Value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " s",
                d => Plugin.HoldSeconds.Value = Mathf.Clamp(Mathf.Round(Plugin.HoldSeconds.Value) + d, 1f, 15f));
            AddSwitch("While holding", Plugin.LockMovement, "Can't move", "Can move");
            AddSwitch("Leave from", Plugin.MustBeInSpider, "Spider only", "Anywhere");
            AddSwitch("Key hints", Plugin.ShowHint);
            AddSwitch("Weapon keys", Plugin.WeaponKeys, "On", "Off");
            Add("On defeat", "What you lose when the spider is destroyed: all kept upgrades, only those bought in that run, or nothing.",
                () => Plugin.OnDefeat.Value == DefeatRule.LoseEverything ? "Lose all" : Plugin.OnDefeat.Value == DefeatRule.LoseThisRun ? "Lose this run" : "Lose nothing",
                d => Plugin.OnDefeat.Value = (DefeatRule)(((int)Plugin.OnDefeat.Value + d + 3) % 3));
            AddMultiplier("Dust earned", Plugin.DustMultiplier);
            AddMultiplier("Ore collected", Plugin.OreMultiplier);
            AddMultiplier("Vacuum storage", Plugin.VacuumMultiplier);

            AddSwitch("Machine gun", Plugin.MachineGun, "Kept", "Not kept");
            AddSwitch("Exosuit", Plugin.Exosuit, "Kept", "Not kept");
            AddSwitch("Sonar", Plugin.Sonar, "Kept", "Not kept");
            AddSwitch("Other weapons", Plugin.OtherWeapons, "Kept", "Not kept");
            AddSwitch("Gadgets", Plugin.Gadgets, "Kept", "Not kept");
            AddSwitch("Spider", Plugin.Spider, "Kept", "Not kept");
            AddSwitch("Upgrade chips", Plugin.Chips, "Kept", "Not kept");
            AddSwitch("Found weapons", Plugin.FoundWeapons, "Kept", "Not kept");
            AddSwitch("Found gadgets", Plugin.FoundGadgets, "Kept", "Not kept");
        }

        private void ResetAll()
        {
            foreach (ConfigDefinition d in Plugin.Settings.Keys.ToArray()) Plugin.Settings[d].BoxedValue = Plugin.Settings[d].DefaultValue;
            // The default key may be one the player has since given to the game.
            bool taken = used.Contains(Plugin.LeaveKey.Value);
            Refresh();
            Say(taken ? "Settings reset, but the game now uses " + Keys.Name(Plugin.LeaveKey.Value) + ". Pick another leave key." : "All settings are back to default.", taken);
        }

        // ---- Input ----

        private void Update()
        {
            if (closing) return;
            if (!owner || !owner.gameObject.activeInHierarchy) { Close(); return; }
            if (listening) { Capture(); return; }
            Gamepad pad = Gamepad.current;
            if (Input.GetKeyDown(KeyCode.Escape) || pad != null && pad.buttonEast.wasPressedThisFrame) Close();
            else if (Input.GetKeyDown(KeyCode.UpArrow) || pad != null && (pad.dpad.up.wasPressedThisFrame || pad.leftStick.up.wasPressedThisFrame)) Move(-1);
            else if (Input.GetKeyDown(KeyCode.DownArrow) || pad != null && (pad.dpad.down.wasPressedThisFrame || pad.leftStick.down.wasPressedThisFrame)) Move(1);
            else if (Input.GetKeyDown(KeyCode.LeftArrow) || pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame)) Side(-1);
            else if (Input.GetKeyDown(KeyCode.RightArrow) || pad != null && (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame)) Side(1);
            else if (Input.GetKeyDown(KeyCode.Return) || pad != null && pad.buttonSouth.wasPressedThisFrame) Activate(1);
        }

        private void Move(int by) { Select((selected + by + rows.Count) % rows.Count); }

        private void Side(int by) { if (rows[selected].Step != null) Activate(by); }

        private void Select(int index)
        {
            if (listening) StopListening();
            for (int i = 0; i < rows.Count; i++) rows[i].Frame.color = i == index ? Overlay.Yellow : new Color(0f, 0f, 0f, 0f);
            selected = index;
            Say(rows[index].Help, false);
        }

        private void Activate(int by)
        {
            Row row = rows[selected];
            if (row.Step == null) { Listen(); return; }
            row.Step(by);
            row.Text.text = row.Value();
            AdvancedAudioManager.PlayButtonUI();
        }

        private void Listen()
        {
            listening = true;
            rows[selected].Text.text = "...";
            Say("Press the new key, or Escape to keep " + Keys.Name(Plugin.LeaveKey.Value) + ".", false);
            AdvancedAudioManager.PlayButtonUI();
        }

        private void StopListening()
        {
            listening = false;
            Refresh();
        }

        private void Capture()
        {
            Gamepad pad = Gamepad.current;
            if (Input.GetKeyDown(KeyCode.Escape) || pad != null && pad.buttonEast.wasPressedThisFrame) { Select(selected); return; }
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (!Keys.IsKeyboard(k) || !Input.GetKeyDown(k)) continue;
                if (used.Contains(k))
                {
                    Say("The game already uses " + Keys.Name(k) + ". Press another key.", true);
                    AdvancedAudioManager.PlayButtonUI(false);
                    return;
                }
                Plugin.LeaveKey.Value = k;
                StopListening();
                Say("You now leave with " + Keys.Name(k) + ".", false);
                AdvancedAudioManager.PlayButtonUI();
                return;
            }
        }

        private void Refresh() { foreach (Row r in rows) r.Text.text = r.Value(); }

        private void Say(string text, bool warning)
        {
            help.text = text;
            help.color = warning ? Overlay.Red : Pink;
        }

        // ---- Drawing. One unit is one of the game's pixels at 640x360. ----

        private void Build()
        {
            foreach (Sprite s in Resources.FindObjectsOfTypeAll<Sprite>()) sprites[s.name] = s;
            used = Keys.UsedByGame();
            if (Plugin.WeaponKeys.Value) used.UnionWith(WeaponKeys.Normal);

            Image shade = Box("Shade", transform, null, new Color(0f, 0f, 0f, 0.6f), 0f, 0f, 0f, 0f);
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = Vector2.one;
            shade.raycastTarget = true;

            Image back = Box("Panel", transform, "Message_Background", Color.white, 0f, 0f, 530f, 312f);
            panel = back.rectTransform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            Image header = Box("Header", panel, "header_with_cubes", Color.white, 165f, 10f, 200f, 20f);
            Label("Permanent Upgrades", header.transform, 0f, 0f, 200f, 20f, 8f, Overlay.Yellow, TextAlignmentOptions.Midline);
            Label("Leaving and rewards", panel, 17f, -22f, 240f, 20f, 7f, Overlay.Yellow, TextAlignmentOptions.MidlineLeft);
            Label("Upgrades to carry over", panel, 271f, -22f, 240f, 20f, 7f, Overlay.Yellow, TextAlignmentOptions.MidlineLeft);
            help = Label("", panel, 16f, -253f, 498f, 24f, 6f, Pink, TextAlignmentOptions.Midline);
            help.enableWordWrapping = true;

            AddSettings();
            TextButton("Reset", 165f, ResetAll);
            TextButton("Done", 275f, Close);
            Image exit = Box("Close", panel, "exit_button_back_white", new Color(0.16f, 0.11f, 0.14f), 502f, 9f, 20f, 20f);
            Box("Outline", exit.transform, "exit_button_frame", Color.white, 0f, 0f, 20f, 20f);
            Box("Cross", exit.transform, "cancel_icon", Overlay.Yellow, 5f, -5f, 10f, 10f);
            exit.raycastTarget = true;
            On(exit, Close, null);
            Select(0);
        }

        private void TextButton(string text, float x, Action click)
        {
            Image b = Box(text, panel, "button_unselect", Color.white, x, -281f, 90f, 20f);
            TextMeshProUGUI label = Label(text, b.transform, 0f, 0f, 90f, 20f, 7f, new Color(0.57f, 0.61f, 0.78f), TextAlignmentOptions.Midline);
            b.raycastTarget = true;
            On(b, () => { if (listening) StopListening(); click(); }, null);
        }

        private void Arrow(Transform row, string sprite, float x, int index, int by)
        {
            Image a = Box(by < 0 ? "Previous" : "Next", row, sprite, Color.white, x, -6f, 7f, 10f);
            a.raycastTarget = true;
            a.raycastPadding = new Vector4(-4f, -7f, -4f, -7f);
            On(a, () => { Select(index); Activate(by); }, () => { if (!listening) Select(index); });
        }

        private static void On(Image image, Action click, Action enter)
        {
            Clickable c = image.gameObject.AddComponent<Clickable>();
            c.Click = click;
            c.Enter = enter;
        }

        // x and y are measured from the parent's top left corner.
        private static void Place(RectTransform r, Transform parent, float x, float y, float w, float h)
        {
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
        }

        private Image Box(string name, Transform parent, string sprite, Color color, float x, float y, float w, float h)
        {
            Image i = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            Place(i.rectTransform, parent, x, y, w, h);
            Sprite s;
            if (sprite != null && sprites.TryGetValue(sprite, out s))
            {
                i.sprite = s;
                i.type = s.border == Vector4.zero ? Image.Type.Simple : Image.Type.Sliced;
                i.pixelsPerUnitMultiplier = 100f / s.pixelsPerUnit; // corners at one unit per pixel
            }
            else if (sprite == "Message_Background") color = new Color(0.16f, 0.11f, 0.14f);
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        private TextMeshProUGUI Label(string text, Transform parent, float x, float y, float w, float h, float size, Color color, TextAlignmentOptions align)
        {
            TextMeshProUGUI t = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            Place(t.rectTransform, parent, x, y, w, h);
            if (font) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = false;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }
    }
}
