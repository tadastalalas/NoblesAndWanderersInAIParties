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
    private bool _compatPatchesAttempted;

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        _harmony = new Harmony(ModInfo.HarmonyId);
        // Assembly passed explicitly: the no-argument PatchAll() takes it from the call stack, which under the
        // module loader can be the loader's assembly, so no patch would be applied.
        _harmony.PatchAll(typeof(SubModule).Assembly);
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
        campaignGameStarter.AddBehavior(new ServiceRecordsBehavior());
        campaignGameStarter.AddBehavior(new BattleRecordsBehavior());
        campaignGameStarter.AddBehavior(new WanderersInPartiesBehavior());
        campaignGameStarter.AddBehavior(new AiPartyRoleBehavior());
        campaignGameStarter.AddBehavior(new FollowPlayerBehavior());
        campaignGameStarter.AddBehavior(new TownRoamBehavior());
        campaignGameStarter.AddBehavior(new WipPartyIntegrityBehavior());
        campaignGameStarter.AddBehavior(new NobleClanFoundingBehavior());
        // Wrappers over the active models: concrete types, so AddModel<T> sets BaseModel.
        campaignGameStarter.AddModel(new WipGenericXpModel());
        campaignGameStarter.AddModel(new WipCompanionHiringPriceCalculationModel());
        campaignGameStarter.AddModel(new WipClanTierModel());
        campaignGameStarter.AddModel(new WipArmyManagementCalculationModel());
        // WipMobilePartyFoodConsumptionModel must come after every other mod's: see MBGameManagerPatch.
    }

    protected override void OnBeforeInitialModuleScreenSetAsRoot()
    {
        base.OnBeforeInitialModuleScreenSetAsRoot();
        if (_compatPatchesAttempted || _harmony == null) return;
        _compatPatchesAttempted = true;

        InnWanderersBehaviorCreateHeroForVillagePatch.TryApply(_harmony);
        InnWanderersBehaviorActivateInnWanderersAtVillagePatch.TryApply(_harmony);
        HarvestAndProductionCompat.TryApply(_harmony);
        HarvestAndProductionFoodCompat.TryApply(_harmony);
    }
}
