// The run in progress and how it ends.
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace PermanentUpgrades
{
    // The run in progress. Nothing bought is kept until the run is left early or won.
    internal static class Run
    {
        internal static readonly List<string> Bought = new List<string>();
        internal static bool Decided, LeftEarly;
        internal static SpiderEntity Spider;
        internal static CameraEntity Camera;
        internal static TurretEntity Turrets;
        internal static PlayerEntity Player;
        internal static int LastTickFrame = -10;
        private static TalentInjector current;

        internal static void Enter(TalentInjector inj)
        {
            if (ReferenceEquals(inj, current)) return;
            current = inj;
            Bought.Clear();
            Decided = false;
            LeftEarly = false;
            Upgrades.failed.Clear();
        }

        internal static int Count()
        {
            List<string> kept = Store.Current();
            return Bought.Count + (kept == null ? 0 : kept.Count);
        }

        internal static void Keep(string why, bool show = true)
        {
            if (Decided) return;
            Store.Keep(Bought);
            Bought.Clear();
            Decided = true;
            Plugin.Log.LogInfo(why + ": kept " + Count() + " upgrades");
            if (show) Overlay.Show(why + ". Upgrades kept: " + Count(), 8f);
        }

        internal static void Lose()
        {
            if (Decided) return;
            DefeatRule rule = Plugin.OnDefeat.Value;
            int lost = rule == DefeatRule.LoseEverything ? Count() : rule == DefeatRule.LoseThisRun ? Bought.Count : 0;
            Bought.Clear();
            Decided = true;
            if (rule == DefeatRule.LoseEverything) Store.Lose();
            Plugin.Log.LogInfo("Defeated: lost " + lost + " upgrades");
            if (lost > 0) Overlay.Show("Defeated. Upgrades lost: " + lost, 8f);
        }

        // The game stops ticking while paused or in a menu, so a recent tick means normal play.
        internal static bool InPlay()
        {
            return !Decided && Time.frameCount - LastTickFrame <= 2 && Spider != null && Spider.IsShowingDeathScreen
                && Spider.HealthInternal.IsAlive;
        }
    }

    [HarmonyPatch(typeof(SpiderEntity), "OnDeath")]
    internal static class DefeatPatch
    {
        private static void Prefix(SpiderEntity __instance)
        {
            try
            {
                // The story ending destroys the spider on purpose, and shows no defeat screen.
                if (__instance.IsShowingDeathScreen) Run.Lose();
                else Run.Keep("Run finished");
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }

    [HarmonyPatch(typeof(EndGameCutscrene), "OnEyeDeath")]
    internal static class WinPatch
    {
        private static void Prefix()
        {
            try { Run.Keep("Victory"); }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }

    [HarmonyPatch(typeof(FinalDLCGameCutscene), "OnBossDefeat")]
    internal static class DlcWinPatch
    {
        private static void Prefix()
        {
            try { Run.Keep("Victory"); }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }

    // Runs only while a run is loaded and unpaused, so the hero, drill and turret exist by now.
    [HarmonyPatch(typeof(SessionEntitiesInitable), "Tick")]
    internal static class SessionTickPatch
    {
        private static readonly AccessTools.FieldRef<SessionEntitiesInitable, IList<ISessionEntity>> Entities =
            AccessTools.FieldRefAccess<SessionEntitiesInitable, IList<ISessionEntity>>("Entities");
        private static readonly AccessTools.FieldRef<TurretEntity, TalentInjector> Injector =
            AccessTools.FieldRefAccess<TurretEntity, TalentInjector>("TalentInjector");
        private static float next;

        private static void Postfix(SessionEntitiesInitable __instance)
        {
            if (!__instance.IsInited) return;
            Run.LastTickFrame = Time.frameCount;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 0.5f;
            try
            {
                TurretEntity turret = null;
                PlayerEntity player = null;
                foreach (ISessionEntity e in Entities(__instance))
                {
                    if (e is TurretEntity) turret = (TurretEntity)e;
                    else if (e is PlayerEntity) player = (PlayerEntity)e;
                    else if (e is SpiderEntity) Run.Spider = (SpiderEntity)e;
                    else if (e is CameraEntity) Run.Camera = (CameraEntity)e;
                }
                if (turret == null || turret.Turret == null || player == null || player.HeroEntity == null) return;
                Run.Turrets = turret;
                Run.Player = player;
                TalentInjector injector = Injector(turret);
                Weapons.Restore(turret, injector);
                Gadgets.Restore(injector);
                Upgrades.Replay(injector);
                GadgetTips.Refresh();
            }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
