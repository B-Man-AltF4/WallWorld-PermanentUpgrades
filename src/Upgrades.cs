// Notes which upgrades are bought and applies the kept ones to a new run.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace PermanentUpgrades
{
    internal static class Upgrades
    {
        private static readonly AccessTools.FieldRef<TalentInjector, List<ITalentContainer>> Containers =
            AccessTools.FieldRefAccess<TalentInjector, List<ITalentContainer>>("TalentContainers");
        private static readonly AccessTools.FieldRef<TalentInjector, List<TalentDescription>> Schemed =
            AccessTools.FieldRefAccess<TalentInjector, List<TalentDescription>>("SchemedTalents");

        private static bool replaying;
        internal static readonly HashSet<string> failed = new HashSet<string>();

        private static bool Enabled(TalentInjector inj, TalentDescription t)
        {
            if (t.IsConsumable) return false;
            if (t.IsSecret && !Plugin.Chips.Value) return false;
            string n = t.name;
            if (n.StartsWith("WeaponMachinegun")) return Plugin.MachineGun.Value;
            if (n.StartsWith("Exosuit_")) return Plugin.Exosuit.Value;
            if (n.StartsWith("ResourceRadar_")) return Plugin.Sonar.Value;
            if (n.StartsWith("Frame_")) return Plugin.Spider.Value;
            foreach (ITalentContainer c in Containers(inj))
            {
                if (c is TurretEntity && c.Talents.Contains(t)) return Plugin.OtherWeapons.Value;
                if (c is SpiderEntity && c.Talents.Contains(t)) return Plugin.Spider.Value;
            }
            return n.StartsWith("Weapon") ? Plugin.OtherWeapons.Value : Plugin.Gadgets.Value;
        }

        internal static void Record(TalentInjector inj, TalentDescription t)
        {
            if (replaying || !t || !inj.IsTalentBought(t) || !Enabled(inj, t)) return;
            Run.Enter(inj);
            if (Run.Decided || Run.Bought.Contains(t.name)) return;
            if (Plugin.OnDefeat.Value == DefeatRule.LoseNothing) Store.Keep(new[] { t.name });
            else Run.Bought.Add(t.name);
        }

        // Applies every saved upgrade whose weapon or gadget is available in this run and not applied yet.
        internal static void Replay(TalentInjector inj)
        {
            Run.Enter(inj);
            if (Run.Decided) return;
            List<string> saved = Store.Current();
            if (saved == null || saved.Count == 0) return;

            replaying = true;
            try
            {
                foreach (string name in saved)
                {
                    if (failed.Contains(name)) continue;
                    TalentDescription t = Find(inj, name);
                    if (!t || inj.IsTalentBought(t) || !Enabled(inj, t)) continue;
                    // The UI lists upgrades before their item exists, so it doesn't count as an owner.
                    if (!Containers(inj).Any(c => !(c is TalentInjectUI) && c.Talents.Contains(t))) continue;
                    try
                    {
                        if (t.IsSecret && !Schemed(inj).Contains(t)) Schemed(inj).Add(t);
                        inj.SetTalent(t);
                        Plugin.Log.LogInfo("Applied " + name);
                    }
                    catch (Exception e)
                    {
                        failed.Add(name);
                        Plugin.Log.LogError("Could not apply " + name + ": " + e);
                    }
                }
            }
            finally
            {
                replaying = false;
            }
        }

        // Only looks in opened branches: a branch opens when its weapon or gadget is found.
        private static TalentDescription Find(TalentInjector inj, string name)
        {
            foreach (BranchDescription b in inj.Branches)
            {
                if (!b) continue;
                foreach (TalentData d in b.Talents)
                {
                    if (!d.Talent || d.Talent.name != name) continue;
                    // The game hides row 0 outside the DLC.
                    if (d.Position.y == 0 && !ShortAccess.IsDLCSession) return null;
                    return d.Talent;
                }
            }
            return null;
        }
    }

    [HarmonyPatch(typeof(TalentInjector), "SetTalent")]
    internal static class SetTalentPatch
    {
        private static void Postfix(TalentInjector __instance, TalentDescription talent)
        {
            try { Upgrades.Record(__instance, talent); }
            catch (Exception e) { Plugin.Log.LogError("Could not save upgrade: " + e); }
        }
    }
}
