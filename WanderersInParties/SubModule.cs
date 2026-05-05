using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using WanderersInParties.Core;
using WanderersInParties.Patches;

namespace WanderersInParties
{
    public class SubModule : MBSubModuleBase
    {
        private Harmony? _harmony;
        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            _harmony = new Harmony("WanderersInPartiesHarmonyPatch");
            _harmony.PatchAll();
            BESICompatibilityPatch.TryApply(_harmony);
        }

        protected override void OnSubModuleUnloaded()
        {
            base.OnSubModuleUnloaded();
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            base.OnGameStart(game, gameStarterObject);
            if (Campaign.Current is Campaign campaign && campaign.GameMode == CampaignGameMode.Campaign)
            {
                CampaignGameStarter campaignGameStarter = (CampaignGameStarter)gameStarterObject;
                campaignGameStarter.AddBehavior(new WanderersInPartiesBehavior());
            }
        }
    }
}