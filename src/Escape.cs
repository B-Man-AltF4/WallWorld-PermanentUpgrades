// Leaving a run early: hold the key. While it is held the spider braces itself and can't fire or move.
// Then it flies off past the camera (Flight.cs). Letting go cancels.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PermanentUpgrades
{
    internal static class Escape
    {
        private const float StepTimeout = 4f;
        internal static bool Holding;
        private static bool wanted;
        private static float holdLeft;

        private static readonly AccessTools.FieldRef<SpiderEntity, TurretEntity> Turrets =
            AccessTools.FieldRefAccess<SpiderEntity, TurretEntity>("Turret");

        // Dashes make the spider immortal for a moment, story scenes for longer.
        internal static bool CanStart() { return Run.InPlay() && !Run.Spider.HealthInternal.IsImmortal; }

        internal static bool InPosition() { return !Plugin.MustBeInSpider.Value || Run.Spider.IsPlayerAttached; }

        private static bool CanFinish()
        {
            SpiderEntity.SpiderStatus s = Run.Spider.CurrentStatus;
            return CanStart() && !Run.Spider.IsDash && s != SpiderEntity.SpiderStatus.Docking && s != SpiderEntity.SpiderStatus.Undocking;
        }

        internal static void Update()
        {
            KeyCode key = Plugin.LeaveKey.Value;
            bool keyHeld = Input.GetKey(key);
            if (Input.GetKeyDown(key) && !Holding && Run.InPlay()) wanted = true;
            if (!keyHeld) wanted = false;
            if (wanted && CanStart()) Begin(); // pressed during a dash: starts when the dash ends
            if (Holding) Hold(key, keyHeld);
        }

        private static void Begin()
        {
            wanted = false;
            if (!InPosition())
            {
                Overlay.Show("Get back in the spider to leave early.", 3f);
                return;
            }
            holdLeft = Plugin.HoldSeconds.Value;
            Holding = true;
            CeaseFire();
        }

        private static void Hold(KeyCode key, bool keyHeld)
        {
            if (!keyHeld || !Run.InPlay() || !InPosition())
            {
                Holding = false;
                // On defeat its own message is already showing.
                if (!Run.Decided) Overlay.Show("Escape cancelled. Hold " + Keys.Name(key) + " for " + Plugin.HoldSeconds.Value
                    + (Plugin.HoldSeconds.Value == 1f ? " second" : " seconds") + " to leave.", 3f);
                return;
            }
            holdLeft = Mathf.Max(0f, holdLeft - Mathf.Min(Time.unscaledDeltaTime, 0.1f));
            if (holdLeft <= 0f && CanFinish())
            {
                Holding = false;
                Leave();
                return;
            }
            string left = holdLeft.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
            Overlay.Show("<size=170%>ESCAPING IN " + left + "</size>\n" + (Plugin.LockMovement.Value ? "CONTROLS" : "WEAPONS")
                + " OFF. Let go of " + Keys.Name(key) + " to stay.\nUpgrades kept: " + Run.Count(), 1f, Overlay.Red);
        }

        private static void CeaseFire()
        {
            ITurret t = Turrets(Run.Spider).Turret;
            if (!t) return;
            t.CleanUp(); // drops a charged shot; ShootFinish would fire it
            // Two weapons fire bursts on their own timer and stop when this is cleared.
            FieldInfo burst = t.GetType().GetField("IsAttackStarted", BindingFlags.Instance | BindingFlags.NonPublic);
            if (burst != null) burst.SetValue(t, false);
        }

        private static void Leave()
        {
            SpiderEntity s = Run.Spider;
            Run.Keep("You left early", false);
            Overlay.Clear();
            Run.LeftEarly = true;
            s.HealthInternal.IsImmortal = true;
            Turrets(s).SetActive(false);
            AccessTools.Method(typeof(SpiderEntity), "UnsubscribeInput").Invoke(s, null);
            s.StopForce();
            // With the pilot out mining the spider can't fly off, so it self-destructs.
            if (s.IsPlayerAttached) Overlay.instance.StartCoroutine(Leap(s));
            else s.Spider.Kill(EndScreen, false);
        }

        private static void EndScreen() { Windows.Core.WindowsAggregator.SetWindow("DeathScreen", true); }

        private static IEnumerator Leap(SpiderEntity s)
        {
            Spider view = s.Spider;
            if (s.CurrentStatus == SpiderEntity.SpiderStatus.Immobilized)
            {
                bool done = false;
                float limit = Time.time + StepTimeout;
                view.Undock(() => done = true, false);
                while (view && !done && Time.time < limit) yield return null;
            }
            if (!view) yield break;
            Turrets(s).IsCanSwitchTurret = false;
            yield return Flight.Play(view, EndScreen);
        }
    }

    // While escaping, the weapon is kept idle the same way the game does when it locks input.
    [HarmonyPatch(typeof(TurretEntity), "Tick")]
    internal static class NoFiringPatch
    {
        private static bool Prefix(TurretEntity __instance)
        {
            if (!Escape.Holding) return true;
            if (__instance.Turret) __instance.Turret.CleanUp();
            return false;
        }
    }

    [HarmonyPatch(typeof(TurretEntity), "OnShootStart")]
    internal static class NoTriggerPatch { private static bool Prefix() { return !Escape.Holding; } }

    // Letting go of the trigger is what fires charged weapons.
    [HarmonyPatch(typeof(TurretEntity), "OnShootFinish")]
    internal static class NoReleasePatch { private static bool Prefix() { return !Escape.Holding; } }

    // The game sends the movement direction every frame, so 0 stops the spider and it moves again after letting go.
    [HarmonyPatch(typeof(SpiderEntity), "Move")]
    internal static class NoMovingPatch
    {
        private static void Prefix(ref float move) { if (Escape.Holding && Plugin.LockMovement.Value) move = 0f; }
    }

    [HarmonyPatch]
    internal static class NoDockingPatch
    {
        private static System.Collections.Generic.IEnumerable<MethodBase> TargetMethods()
        {
            return new[] { "Docking", "Undocking", "DeattachPlayer", "OpenShop" }.Select(n => (MethodBase)AccessTools.Method(typeof(SpiderEntity), n));
        }

        private static bool Prefix() { return !(Escape.Holding && Plugin.LockMovement.Value); }
    }

    // Blocked abilities are not used up.
    [HarmonyPatch(typeof(AbilityIconUI), "Activate")]
    internal static class NoAbilityPatch
    {
        private static readonly AccessTools.FieldRef<AbilityIconUI, PlayerEntity> Player =
            AccessTools.FieldRefAccess<AbilityIconUI, PlayerEntity>("Player");
        private static readonly MethodInfo GetAbility = AccessTools.Method(typeof(PlayerEntity), "GetAbility", new[] { typeof(string) });

        private static bool Prefix(AbilityIconUI __instance)
        {
            if (!Escape.Holding) return true;
            object a = GetAbility.Invoke(Player(__instance), new object[] { __instance.Name });
            bool attack = a is RocketAbility || a is SpiderLaserLauncherAbility || a is DevastatorAbility
                || a is TeslaCoilAbility || a is ShockWaveAbility;
            bool move = a is DashUpAbility || a is DashDownAbility || a is JumpSpiderAbility;
            return !attack && !(move && Plugin.LockMovement.Value);
        }
    }
}
