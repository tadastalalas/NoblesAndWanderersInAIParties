using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Diagnostics;
using WanderersInParties.Models;

namespace WanderersInParties.Compat;

// WIP-FEATURE: A party led by a hired AI wanderer eats and buys food, with Harvest And Production's own food rules | gate: Harvest And Production installed | Postfix: not wrapped, because its food features only work while the active food model is its own class
internal static class HarvestAndProductionFoodCompat
{
    private const string ModelTypeName = HarvestAndProductionCompat.ModName + ".Models.FoodConsumptionModel";

    internal static void TryApply(Harmony harmony)
    {
        try
        {
#pragma warning disable BHA0003
            Type? type = AccessTools.TypeByName(ModelTypeName);
#pragma warning restore BHA0003
            if (type == null) return;

            MethodInfo? method = AccessTools.DeclaredMethod(type, nameof(MobilePartyFoodConsumptionModel.DoesPartyConsumeFood), [typeof(MobileParty)]);
            if (method == null)
            {
                WipLog.Warn("Harvest And Production changed: parties led by hired wanderers don't eat (no DoesPartyConsumeFood in its food model).");
                return;
            }
            harmony.Patch(method, postfix: new HarmonyMethod(typeof(HarvestAndProductionFoodCompat), nameof(Postfix)));
        }
        catch (Exception e)
        {
            WipLog.Error("Harvest And Production's food model could not be patched: parties led by hired wanderers don't eat.", e);
        }
    }

    internal static bool IsItsModel(MobilePartyFoodConsumptionModel? model) =>
        model?.GetType().Assembly.GetName().Name == HarvestAndProductionCompat.ModName;

    private static void Postfix(MobileParty mobileParty, ref bool __result)
    {
        if (!__result && mobileParty != null && WipMobilePartyFoodConsumptionModel.IsLedByHiredWanderer(mobileParty)) __result = true;
    }
}
