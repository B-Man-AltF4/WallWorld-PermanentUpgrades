// A key for each weapon: 5 machine gun, 6 shotgun, 7 stake thrower and so on, in the game's own order. Only keys the
// game leaves free are used, so rockets, coil, laser and devastator stay on 1 to 4.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace PermanentUpgrades
{
    internal static class WeaponKeys
    {
        private const float KeepTrying = 1.5f; // seconds, while the last switch finishes or a weapon is charging

        // The first ten are the normal keys in weapon order. The rest step in when the player gave one of them to the game.
        private static readonly KeyCode[] Row =
        {
            KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0, KeyCode.G, KeyCode.H, KeyCode.V, KeyCode.N,
            KeyCode.J, KeyCode.K, KeyCode.U, KeyCode.M, KeyCode.L, KeyCode.I, KeyCode.O, KeyCode.P, KeyCode.T
        };

        private static readonly AccessTools.FieldRef<TurretEntity, List<ITurret>> Turrets = AccessTools.FieldRefAccess<TurretEntity, List<ITurret>>("Turrets");
        private static readonly AccessTools.FieldRef<TurretEntity, int> Current = AccessTools.FieldRefAccess<TurretEntity, int>("CurrentTurretId");
        private static readonly AccessTools.FieldRef<TurretEntity, ITurretInput> Input_ = AccessTools.FieldRefAccess<TurretEntity, ITurretInput>("Input");
        private static readonly AccessTools.FieldRef<PlayerInputSystemHandler, List<string>> Locked = AccessTools.FieldRefAccess<PlayerInputSystemHandler, List<string>>("InputLocked");
        private static readonly System.Reflection.MethodInfo Switch = AccessTools.Method(typeof(TurretEntity), "TrySwitchTurret");
        private static KeyCode[] keys; // by weapon
        private static KeyCode leaveKey; // the one the keys were chosen around
        private static TurretDescription wanted;
        private static float wantedUntil;

        internal static IEnumerable<KeyCode> Normal { get { return Row.Take(10); } }

        // Choose again, because the player may have changed the game's keys.
        internal static void Forget() { keys = null; }

        private static KeyCode[] Choose(int count)
        {
            HashSet<KeyCode> used = Keys.UsedByGame();
            used.Add(Plugin.LeaveKey.Value);
            KeyCode[] chosen = Row.Take(count).Select(k => used.Contains(k) ? KeyCode.None : k).ToArray();
            Queue<KeyCode> spare = new Queue<KeyCode>(Row.Skip(count).Where(k => !used.Contains(k)));
            for (int i = 0; i < chosen.Length; i++) if (chosen[i] == KeyCode.None && spare.Count > 0) chosen[i] = spare.Dequeue();
            return chosen;
        }

        // The weapons in this run with their keys. Empty while there is nothing to choose from.
        internal static List<KeyValuePair<KeyCode, TurretDescription>> Owned()
        {
            List<KeyValuePair<KeyCode, TurretDescription>> list = new List<KeyValuePair<KeyCode, TurretDescription>>();
            TurretEntity t = Run.Turrets;
            if (!Plugin.WeaponKeys.Value || t == null || t.TurretsQuantity < 2) return list;
            if (keys == null || leaveKey != Plugin.LeaveKey.Value)
            {
                leaveKey = Plugin.LeaveKey.Value;
                keys = Choose(10);
            }
            List<TurretDescription> all = Weapons.Settings(t).Turrets;
            for (int i = 0; i < all.Count && i < keys.Length; i++)
                if (all[i] && t.HasTurret(all[i]) && keys[i] != KeyCode.None) list.Add(new KeyValuePair<KeyCode, TurretDescription>(keys[i], all[i]));
            return list;
        }

        internal static TurretDescription Selected()
        {
            List<ITurret> all = Turrets(Run.Turrets);
            int i = Current(Run.Turrets);
            return i < all.Count ? all[i].Description : null;
        }

        internal static void Update()
        {
            if (!Plugin.WeaponKeys.Value || Run.Turrets == null || !Run.InPlay() || Escape.Holding) { wanted = null; return; }
            TurretEntity t = Run.Turrets;
            foreach (KeyValuePair<KeyCode, TurretDescription> w in Owned())
                if (Input.GetKeyDown(w.Key))
                {
                    wanted = w.Value;
                    wantedUntil = Time.unscaledTime + KeepTrying;
                }
            if (wanted == null) return;
            PlayerInputSystemHandler input = Input_(t) as PlayerInputSystemHandler;
            // Only at the controls, like the game's own switching.
            if (!t.State || Time.unscaledTime > wantedUntil || input != null && Locked(input).Contains("Turret_SwitchNext")) { wanted = null; return; }
            List<ITurret> all = Turrets(t);
            int target = all.FindIndex(x => x.Description == wanted), now = Current(t);
            if (target >= 0 && target != now) Switch.Invoke(t, new object[] { (target - now + all.Count) % all.Count });
            if (target < 0 || Current(t) == target) wanted = null;
        }
    }

    // The game saves changed keys here.
    [HarmonyPatch(typeof(BindingOption), "Save")]
    internal static class KeySettingsPatch
    {
        private static void Postfix() { WeaponKeys.Forget(); }
    }
}
