// Which keys the game already uses, so the leave key can never clash with one.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PermanentUpgrades
{
    internal static class Keys
    {
        internal static string Name(KeyCode k)
        {
            string n = k.ToString();
            return n.StartsWith("Alpha") ? n.Substring(5) : n.Replace("Keypad", "Num ");
        }

        internal static bool IsKeyboard(KeyCode k) { return k > KeyCode.None && k < KeyCode.Mouse0; }

        // The game's default keys, the player's own choices, and keys it reads outside its key settings.
        internal static HashSet<KeyCode> UsedByGame()
        {
            HashSet<KeyCode> used = new HashSet<KeyCode> { KeyCode.Escape, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Tab, KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.Print, KeyCode.SysReq };
            for (KeyCode k = KeyCode.F1; k <= KeyCode.F15; k++) used.Add(k);
            PlayerInput input = new PlayerInput();
            foreach (InputAction action in input)
                for (int i = 0; i < action.bindings.Count; i++)
                {
                    used.UnionWith(FromPath(action.bindings[i].path));
                    used.UnionWith(FromPath(PlayerPrefs.GetString(action.name + i, ""))); // where the game stores changed keys
                }
            input.Dispose();
            return used;
        }

        // "<Keyboard>/leftShift" -> LeftShift. The game writes keys this way, Unity's key list differs a little.
        internal static IEnumerable<KeyCode> FromPath(string path)
        {
            const string prefix = "<Keyboard>/";
            if (path == null || !path.StartsWith(prefix)) return new KeyCode[0];
            string n = path.Substring(prefix.Length);
            switch (n)
            {
                case "ctrl": return new[] { KeyCode.LeftControl, KeyCode.RightControl };
                case "shift": return new[] { KeyCode.LeftShift, KeyCode.RightShift };
                case "alt": return new[] { KeyCode.LeftAlt, KeyCode.RightAlt };
                case "leftCtrl": return new[] { KeyCode.LeftControl };
                case "rightCtrl": return new[] { KeyCode.RightControl };
                case "leftMeta": return new[] { KeyCode.LeftWindows, KeyCode.LeftCommand };
                case "rightMeta": return new[] { KeyCode.RightWindows, KeyCode.RightCommand };
                case "enter": return new[] { KeyCode.Return };
                case "contextMenu": return new[] { KeyCode.Menu };
                case "printScreen": return new[] { KeyCode.Print, KeyCode.SysReq };
            }
            if (n.Length == 1 && char.IsDigit(n[0])) n = "Alpha" + n;
            KeyCode k;
            return Enum.TryParse(n.Replace("numpad", "Keypad"), true, out k) && !char.IsDigit(n[0]) ? new[] { k } : new KeyCode[0];
        }
    }

    // The other way round: the game's own key settings refuse the leave key.
    [HarmonyPatch(typeof(BindingOption), "SaveBinding")]
    internal static class RebindPatch
    {
        private static readonly AccessTools.FieldRef<BindingOption, string[]> Denied =
            AccessTools.FieldRefAccess<BindingOption, string[]>("DeniedControls");

        private static void Prefix(BindingOption __instance, ref string[] __state)
        {
            __state = Denied(__instance);
            if (Keyboard.current == null) return;
            IEnumerable<string> ours = Keyboard.current.allKeys.Select(k => "<Keyboard>/" + k.name).Where(p => Keys.FromPath(p).Contains(Plugin.LeaveKey.Value));
            Denied(__instance) = (__state ?? new string[0]).Concat(ours).ToArray();
        }

        private static void Postfix(BindingOption __instance, string[] __state) { Denied(__instance) = __state; }
    }
}
