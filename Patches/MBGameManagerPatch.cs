using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using WanderersInParties.Compat;
using WanderersInParties.Models;

namespace WanderersInParties.Patches;

// WIP-FEATURE: A party led by a hired AI wanderer eats and buys food, whatever the load order | gate: campaign | Postfix: runs after every module's OnGameStart, so the food model wraps also those of mods loaded below this one; Harvest And Production's stays the active one (see HarvestAndProductionFoodCompat)
[HarmonyPatch(typeof(MBGameManager), nameof(MBGameManager.OnGameStart))]
internal static class MBGameManagerPatch
{
    private static void Postfix(IGameStarter gameStarter)
    {
        if (gameStarter is not CampaignGameStarter starter || Campaign.Current is not Campaign { GameMode: CampaignGameMode.Campaign }) return;
        if (HarvestAndProductionFoodCompat.IsItsModel(starter.GetModel<MobilePartyFoodConsumptionModel>())) return;
        starter.AddModel(new WipMobilePartyFoodConsumptionModel());
    }
}
