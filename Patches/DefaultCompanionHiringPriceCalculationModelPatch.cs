using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Player companion hiring cost multiplier | gate: setting:PlayerCostMultiplier > 0 | Postfix: scales vanilla's price, clamped to int range
[HarmonyPatch(typeof(DefaultCompanionHiringPriceCalculationModel), nameof(DefaultCompanionHiringPriceCalculationModel.GetCompanionHiringPrice))]
internal static class DefaultCompanionHiringPriceCalculationModelPatch
{
    private static void Postfix(Hero companion, ref int __result)
    {
        float multiplier = ModSettings.PlayerCostMultiplier;
        if (__result <= 0 || multiplier <= 0f)
            return;

        long scaled = (long)(__result * (double)multiplier);

        if (scaled > int.MaxValue) scaled = int.MaxValue;
        if (scaled < 0) scaled = 0;

        __result = (int)scaled;
    }
}
