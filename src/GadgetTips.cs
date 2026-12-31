// The spider makes bombs, boosters and generators, but the game never says how to use them: you pull them out with the
// vacuum. This adds that to the game's own row of key tips.
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PermanentUpgrades
{
    internal static class GadgetTips
    {
        private const float InReach = 7f; // of the middle of the spider, which is 11 units high
        private static readonly System.Reflection.MethodInfo Redraw = AccessTools.Method(typeof(InputsStateUI), "OnChangeSpiderStatus");
        private static string shown = "";

        private static string Wanted(out bool drop)
        {
            drop = false;
            if (!Plugin.ShowHint.Value || Run.Player == null || Run.Spider == null) return "";
            SpiderEntity.SpiderStatus s = Run.Spider.CurrentStatus;
            if (s != SpiderEntity.SpiderStatus.WaitingInSpider && s != SpiderEntity.SpiderStatus.Waiting) return "";
            UnitEntity hero = Run.Player.HeroEntity as UnitEntity;
            DrillGun gun = hero == null ? null : hero.GetComponent<DrillGun>();
            if (!gun) return "";
            if (gun.HooverItem)
            {
                drop = true;
                return "Drop";
            }
            if (s != SpiderEntity.SpiderStatus.WaitingInSpider) return "";
            List<string> ready = new List<string>();
            Look(Run.Player.GetAbility<BombAbility>(), "bomb", ready);
            Look(Run.Player.GetAbility<DocStationAbility>(), "booster", ready);
            Look(Run.Player.GetAbility<SeismicGeneratorAbility>(), "generator", ready);
            return ready.Count == 0 ? "" : "Hold: take " + string.Join(", ", ready.ToArray());
        }

        private static void Look(ICarriedItemsContainer from, string name, List<string> ready)
        {
            if (from != null && from.CarriedItems != null && from.CarriedItems.Any(i => (i.Position - Run.Spider.Position).sqrMagnitude < InReach * InReach)) ready.Add(name);
        }

        // Runs twice a second during a run.
        internal static void Refresh()
        {
            bool drop;
            if (Wanted(out drop) == shown) return;
            InputsStateUI tips = Resources.FindObjectsOfTypeAll<InputsStateUI>().FirstOrDefault(u => u.gameObject.scene.IsValid() && u.isActiveAndEnabled);
            if (tips) Redraw.Invoke(tips, new object[] { Run.Spider.CurrentStatus });
        }

        internal static void Add(InputsStateUI tips)
        {
            bool drop;
            shown = Wanted(out drop);
            if (shown == "") return;
            PlayerInputSystemHandler handler = Field<PlayerInputSystemHandler>(tips, "PlayerInput");
            InputAction action = drop ? handler.InternalInput.Targeting.Primary : handler.InternalInput.Targeting.Alternative;
            bool pad = InputModeUtil.CurrentInputMode.IsGamepad();
            string[] keys = action.bindings.Select(b => b.effectivePath).Where(p => p.Contains("Gamepad") == pad).Take(1).ToArray();
            Transform row = Field<Transform>(tips, "Content");
            InputsStateButtonUI tip = Field<InjectedCreatingPrefabsFactory>(tips, "PrefabsFactory").Instantiate(Field<InputsStateButtonUI>(tips, "PrefabInputs"), row);
            tip.SetKeys(keys, Field<InputIconSpriteData>(tips, "currentSpriteData"));
            Field<TextMeshProUGUI>(tip, "Text").text = shown;
            Field<TextMeshProUGUI>(tip, "TextOutlined").text = shown;
            LayoutRebuilder.ForceRebuildLayoutImmediate(tip.RectTransform);
            HorizontalOrVerticalLayoutGroup inside = tip.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (inside) inside.childControlWidth = false; // as the game does with its own
        }

        private static T Field<T>(object from, string name) where T : class { return AccessTools.Field(from.GetType(), name).GetValue(from) as T; }
    }

    [HarmonyPatch(typeof(InputsStateUI), "OnChangeSpiderStatus")]
    internal static class TipsPatch
    {
        private static void Postfix(InputsStateUI __instance)
        {
            try { GadgetTips.Add(__instance); }
            catch (Exception e) { Plugin.Log.LogError(e); }
        }
    }
}
