// Start every run with the gadgets this profile has found: sonar, replicators, drones, bombs...
// The game doesn't remember these, so the mod keeps its own list next to the kept upgrades.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PermanentUpgrades
{
    internal static class Gadgets
    {
        private static TalentInjector last;

        // The gadgets that exist in this session; the DLC has more.
        private static IEnumerable<AbilityDescription> All()
        {
            RelicsSettings r = ShortAccess.Relics;
            return r.Abilities.Keys.Concat(r.Replicators.Keys).Where(IsGadget).Select(d => d.Ability).Distinct();
        }

        internal static bool IsGadget(DraggingRelicDescription r)
        {
            return r && r.Ability && !r.IsTurret && !r.IsScheme && !r.IsBluePrint;
        }

        internal static string PathFor(ProfileEntity p) { return Path.ChangeExtension(Store.PathFor(p), ".gadgets.txt"); }

        private static List<string> Found(ProfileEntity p)
        {
            string path = PathFor(p);
            return File.Exists(path) ? File.ReadAllLines(path).Select(l => l.Trim()).Where(l => l.Length > 0).ToList() : new List<string>();
        }

        // Noted even while the option is off, so turning it on later includes them. Defeat doesn't change this list.
        internal static void Remember(params AbilityDescription[] gadgets)
        {
            ProfileEntity p = Store.Profiles == null ? null : Store.Profiles.ChooseEntity;
            if (p == null) return;
            List<string> found = Found(p);
            string[] added = gadgets.Select(g => g.name).Except(found).ToArray();
            if (added.Length > 0) Store.Write(PathFor(p), found.Concat(added));
        }

        internal static void Restore(TalentInjector inj)
        {
            if (ReferenceEquals(inj, last)) return;
            ProfileEntity p = Store.Profiles == null ? null : Store.Profiles.ChooseEntity;
            if (p == null) return;
            last = inj;
            // A kept upgrade proves its gadget was found, also before the mod had this list.
            List<string> upgrades = Store.Current();
            Remember(All().Where(g => g.Talents != null && g.Talents.Any(t => t && upgrades.Contains(t.name))).ToArray());
            if (!Plugin.FoundGadgets.Value) return;
            List<string> found = Found(p);
            foreach (AbilityDescription g in All().Where(g => found.Contains(g.name)))
            {
                try
                {
                    // Same two steps the game takes on pickup.
                    if (!g.IsUnlocked) g.IsUnlocked = true;
                    if (g.TalentBranch) inj.OpenBranch(g.TalentBranch);
                    Plugin.Log.LogInfo("Restored gadget " + g.name);
                }
                catch (Exception e) { Plugin.Log.LogError("Could not restore gadget " + g.name + ": " + e); }
            }
        }
    }
}
