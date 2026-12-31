// Wall World - Permanent Upgrades (BepInEx 5)
// Settings, and loading of each feature. Every feature is its own file in this folder.
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace PermanentUpgrades
{
    public enum DefeatRule { LoseEverything, LoseThisRun, LoseNothing }

    [BepInPlugin(Id, "Permanent Upgrades", "1.11.0")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Id = "wallworld.permanentupgrades";
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> MachineGun, Exosuit, Sonar, OtherWeapons, Gadgets, Spider, Chips, FoundWeapons, FoundGadgets;
        internal static ConfigEntry<bool> ShowHint, LockMovement, MustBeInSpider, WeaponKeys;
        internal static ConfigEntry<DefeatRule> OnDefeat;
        internal static ConfigEntry<KeyCode> LeaveKey;
        internal static ConfigEntry<float> HoldSeconds;
        internal static ConfigEntry<int> DustMultiplier, OreMultiplier, VacuumMultiplier;
        internal static ConfigFile Settings;

        private void Awake()
        {
            Log = Logger;
            Settings = Config;
            const string keep = "Keep between runs";
            MachineGun = Config.Bind(keep, "MachineGun", true, "Machine gun upgrades.");
            Exosuit = Config.Bind(keep, "Exosuit", true, "Exosuit and drill upgrades.");
            Sonar = Config.Bind(keep, "Sonar", true, "Resource radar upgrades. They apply once you find the radar in a run.");
            OtherWeapons = Config.Bind(keep, "OtherWeapons", true, "Upgrades for other weapons. They apply once you have that weapon in a run.");
            Gadgets = Config.Bind(keep, "Gadgets", true, "Upgrades for all other gadgets (bombs, drones...). They apply once you find the gadget in a run.");
            Spider = Config.Bind(keep, "Spider", false, "Robospider tab upgrades. One-time repairs are never kept.");
            Chips = Config.Bind(keep, "UpgradeChips", false, "Secret upgrades from chips found in caves. If kept, chips can eventually run out of new upgrades to give.");
            FoundWeapons = Config.Bind(keep, "FoundWeapons", true, "Start every run with all weapons this profile has ever found. Digging up one you already have gives an upgrade chip instead.");
            FoundGadgets = Config.Bind(keep, "FoundGadgets", false, "Start every run with all gadgets you have found: sonar, replicators, drones... Finding one again gives an upgrade chip.");

            OnDefeat = Config.Bind("Defeat", "OnDefeat", DefeatRule.LoseEverything,
                "LoseEverything: defeat loses all kept upgrades. LoseThisRun: defeat only loses upgrades bought in that run. LoseNothing: upgrades are kept as soon as you buy them, however the run ends.");

            const string leave = "Leaving early";
            LeaveKey = Config.Bind(leave, "LeaveKey", KeyCode.Y, "Hold it to leave a run and keep your upgrades. None turns leaving early off.");
            HoldSeconds = Config.Bind(leave, "HoldSeconds", 7f, new ConfigDescription("How long the key must be held. You can't fire while holding it.", new AcceptableValueRange<float>(1f, 30f)));
            LockMovement = Config.Bind(leave, "LockMovement", true, "The spider can't move, dash or jump while the key is held. Letting go gives control back at once.");
            MustBeInSpider = Config.Bind(leave, "MustBeInSpider", true, "You can only leave while piloting the spider, not while out mining.");
            ShowHint = Config.Bind(leave, "ShowHint", true, "Show the keys for leaving, weapons and gadgets at the bottom of the screen.");

            WeaponKeys = Config.Bind("Controls", "WeaponKeys", true, "Pick weapons with 5 to 9, 0, G, H, V and N. The game's own keys stay as they are.");

            const string money = "Currency";
            AcceptableValueRange<int> range = new AcceptableValueRange<int>(1, 4);
            DustMultiplier = Config.Bind(money, "DustMultiplier", 1, new ConfigDescription("Multiplies the dust you earn. Dust buys permanent parts in the shop.", range));
            OreMultiplier = Config.Bind(money, "OreMultiplier", 1, new ConfigDescription("Multiplies the ore you bring to the spider. Ore buys upgrades during a run.", range));
            VacuumMultiplier = Config.Bind(money, "VacuumMultiplier", 1, new ConfigDescription("Multiplies how much ore the vacuum can hold, including the storage you unlock in the shop.", range));

            // One at a time, so a game update that breaks one feature leaves the others working.
            Harmony harmony = new Harmony(Id);
            foreach (Type t in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
            {
                if (!t.IsDefined(typeof(HarmonyPatch), false)) continue;
                try { harmony.CreateClassProcessor(t).Patch(); }
                catch (Exception e) { Log.LogError(t.Name + " does not work with this game version and is off: " + e.Message); }
            }

            // The game destroys BepInEx's own object, so the key and messages live on a protected one.
            GameObject host = new GameObject("PermanentUpgrades") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            host.AddComponent<Overlay>();
            Log.LogInfo("Ready, game version " + Application.version);
        }
    }
}
