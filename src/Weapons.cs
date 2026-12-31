// Start every run with the weapons this profile has found.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace PermanentUpgrades
{
    internal static class Weapons
    {
        internal static readonly AccessTools.FieldRef<TurretEntity, TurretSettings> Settings =
            AccessTools.FieldRefAccess<TurretEntity, TurretSettings>("Settings");
        private static TurretEntity last;
        private static readonly HashSet<string> failed = new HashSet<string>();

        // The game itself lists every weapon a profile has found; it just doesn't hand them back.
        internal static void Restore(TurretEntity turrets, TalentInjector inj)
        {
            if (!Plugin.FoundWeapons.Value) return;
            ProfileEntity p = Store.Profiles == null ? null : Store.Profiles.ChooseEntity;
            if (p == null || p.TurretsFound == null) return;
            if (!ReferenceEquals(turrets, last))
            {
                last = turrets;
                failed.Clear();
            }
            foreach (TurretDescription d in Settings(turrets).Turrets)
            {
                if (!d || failed.Contains(d.name) || !p.TurretsFound.Contains(d.name) || turrets.HasTurret(d)) continue;
                try
                {
                    // Same three steps the game takes on pickup.
                    turrets.AddTurret(d);
                    d.IsUnlocked = true;
                    inj.OpenBranch(d.TalentBranch);
                    Plugin.Log.LogInfo("Restored weapon " + d.name);
                }
                catch (Exception e)
                {
                    failed.Add(d.name);
                    Plugin.Log.LogError("Could not restore weapon " + d.name + ": " + e);
                }
            }
        }
    }

    // A weapon or gadget you already have would be an empty reward, so it becomes an upgrade chip.
    [HarmonyPatch(typeof(RelicNotifier), "UnlockRelic")]
    internal static class PickupPatch
    {
        private static readonly AccessTools.FieldRef<RelicNotifier, TalentInjector> Injector =
            AccessTools.FieldRefAccess<RelicNotifier, TalentInjector>("TalentInjector");

        private static void Prefix(RelicNotifier __instance, ref DraggingRelicDescription relic)
        {
            try
            {
                bool gadget = Gadgets.IsGadget(relic);
                if (gadget) Gadgets.Remember(relic.Ability);
                bool owned = gadget ? Plugin.FoundGadgets.Value && relic.Ability.IsUnlocked
                    : Plugin.FoundWeapons.Value && relic && relic.IsTurret && relic.Turret && relic.Turret.IsUnlocked;
                if (!owned) return;
                TalentInjector inj = Injector(__instance);
                bool chipLeft = inj.Branches.Any(b => b && b.Talents.Any(d => d.Talent && d.Talent.IsSecret && !inj.HasSchemeForTalent(d.Talent)));
                if (chipLeft && ShortAccess.Relics.Scheme) relic = ShortAccess.Relics.Scheme;
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
