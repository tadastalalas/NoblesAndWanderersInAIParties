using Bannerlord.UIExtenderEx;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using WanderersInParties.Behaviors;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Models;

namespace WanderersInParties;

public class SubModule : MBSubModuleBase
{
    private Harmony? _harmony;
    private UIExtender? _uiExtender;
    private bool _bePatchesAttempted;

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        _harmony = new Harmony(ModInfo.HarmonyId);
        _harmony.PatchAll();
        _uiExtender = UIExtender.Create(ModInfo.UIExtenderId);
        _uiExtender.Register(typeof(SubModule).Assembly);
        _uiExtender.Enable();
    }

    protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
    {
        base.OnGameStart(game, gameStarterObject);
        if (Campaign.Current is not Campaign { GameMode: CampaignGameMode.Campaign }) return;
        ModSettings.Reload();
        CampaignGameStarter campaignGameStarter = (CampaignGameStarter)gameStarterObject;
        campaignGameStarter.AddBehavior(new WanderersInPartiesBehavior());
        campaignGameStarter.AddBehavior(new AiPartyRoleBehavior());
        campaignGameStarter.AddBehavior(new FollowPlayerBehavior());
        campaignGameStarter.AddBehavior(new TownRoamBehavior());
        // Wrappers over the active models: concrete types, so AddModel<T> sets BaseModel.
        campaignGameStarter.AddModel(new WipGenericXpModel());
        campaignGameStarter.AddModel(new WipCompanionHiringPriceCalculationModel());
        campaignGameStarter.AddModel(new WipClanTierModel());
    }

    protected override void OnBeforeInitialModuleScreenSetAsRoot()
    {
        base.OnBeforeInitialModuleScreenSetAsRoot();
        if (_bePatchesAttempted || _harmony == null) return;
        _bePatchesAttempted = true;

        InnWanderersBehaviorCreateHeroForVillagePatch.TryApply(_harmony);
        InnWanderersBehaviorActivateInnWanderersAtVillagePatch.TryApply(_harmony);
    }
}
