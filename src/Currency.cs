// Multiplies dust and ore as they are earned, and how much ore fits in the vacuum. Prices, refunds and what you already
// own are untouched.
using HarmonyLib;

namespace PermanentUpgrades
{
    // Dust from a destroyed block, when it reaches the player.
    [HarmonyPatch(typeof(DustAdditive), "AddDustInternal")]
    internal static class DustPatch
    {
        private static void Prefix(ref int count) { count *= Plugin.DustMultiplier.Value; }
    }

    // Ore brought back to the spider.
    [HarmonyPatch(typeof(PlayerWalletEntity), "Add", new[] { typeof(ResourcePickData) })]
    internal static class OrePatch
    {
        private static void Prefix(ResourcePickData data) { if (data != null) data.Value *= Plugin.OreMultiplier.Value; }
    }

    // Ore made by replicators.
    [HarmonyPatch(typeof(PlayerWalletEntity), "Add", new[] { typeof(DraggingResourceDescription), typeof(int), typeof(LocalizedString) })]
    internal static class MadeOrePatch
    {
        private static void Prefix(ref int value) { value *= Plugin.OreMultiplier.Value; }
    }

    // The game's base size plus the shop upgrade. The fill bar uses the same number.
    [HarmonyPatch(typeof(ResourceHooverEntity), "StorageSize", MethodType.Getter)]
    internal static class VacuumPatch
    {
        private static void Postfix(ref int __result) { __result *= Plugin.VacuumMultiplier.Value; }
    }
}
