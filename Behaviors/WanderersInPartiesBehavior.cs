using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A wanderer whose relation with the leader of his clan falls below -10 leaves in anger, with his gear, in every clan; with Bellum Civile's loyalty system on: AI clans below -40, the player's clan is left to it | gate: BadRelationRule (off while another mod changes vanilla's CompanionRolesCampaignBehavior.OnHeroRelationChanged)
// WIP-FEATURE: AI lords hire wanderers on settlement entry, contracts and seasonal reviews, yearly promotion, daily noble/wanderer party upkeep, tavern spawns, starting wanderers, family/noble/party-member/hire-refusal dialogues, MCM cleanup buttons, repair of wanderers held prisoner without a clan or left with no party and no settlement (load + hourly) | gate: always (each part gated by its own setting); minor factions get no hiring, contracts, promotions or nobles-in-parties logic
public class WanderersInPartiesBehavior : CampaignBehaviorBase
{
    private readonly RecruitmentService _recruitmentService;
    private readonly PartyManagementService _partyManagementService;
    private readonly EquipmentService _equipmentService;
    private readonly TavernManagementService _tavernManagement;
    private readonly NoblePartyService _noblePartyService;
    private readonly GovernorService _governorService;
    private readonly PromotionService _promotionService;
    private readonly ContractService _contractService;
    private readonly SettlementLocationService _settlementLocationService;
    private readonly StartingWanderersService _startingWanderers;

    private readonly FamilyDialogHandler _familyDialog;
    private readonly NoblePromotionDialogHandler _nobleDialog;
    private readonly PartyMemberDialogHandler _partyMemberDialog;
    private readonly HireRefusalDialogHandler _hireRefusalDialog;
    private readonly PartnerDialogHandler _partnerDialog;
    private readonly WandererIntroductionDialogHandler _wandererIntroductionDialog;

    private readonly ServiceNotices _notices = new();

    private bool _sessionLaunched;

    // Unmet wanderers who died while hired by a clan. Vanilla clears CompanionOf on death, so this is the only record.
    private List<Hero> _employedDeadWanderers = [];

    internal static WanderersInPartiesBehavior? Instance { get; private set; }

    public WanderersInPartiesBehavior()
    {
        Instance = this;

        _partyManagementService = new PartyManagementService();
        _equipmentService = new EquipmentService();
        _recruitmentService = new RecruitmentService(_partyManagementService, _equipmentService);
        _tavernManagement = new TavernManagementService();
        _noblePartyService = new NoblePartyService(_partyManagementService);
        _governorService = new GovernorService();
        _promotionService = new PromotionService(_equipmentService);
        _contractService = new ContractService(_promotionService);
        _settlementLocationService = new SettlementLocationService();
        _startingWanderers = new StartingWanderersService(_equipmentService);

        _familyDialog = new FamilyDialogHandler();
        _nobleDialog = new NoblePromotionDialogHandler(_promotionService);
        _partyMemberDialog = new PartyMemberDialogHandler();
        _hireRefusalDialog = new HireRefusalDialogHandler();
        _partnerDialog = new PartnerDialogHandler();
        _wandererIntroductionDialog = new WandererIntroductionDialogHandler();

        ModSettings.SetMcmButtons(_tavernManagement.RefreshAllTavernWanderers, _tavernManagement.ClearExcessWanderers);
    }

    public override void RegisterEvents()
    {
        CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
        CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, _tavernManagement.OnDailyTickSettlement);
        CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, _tavernManagement.OnGameLoaded);
        CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
        CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, _tavernManagement.OnNewGameCreated);
        CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, OnDailyTick);
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, _settlementLocationService.OnSettlementEntered);
        CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, _settlementLocationService.OnSettlementLeft);
        CampaignEvents.OnClanDestroyedEvent.AddNonSerializedListener(this, _contractService.OnClanDestroyed);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, OnHourlyTick);
        CampaignEvents.HeroPrisonerTaken.AddNonSerializedListener(this, _contractService.OnHeroPrisonerTaken);
        CampaignEvents.TickEvent.AddNonSerializedListener(this, OnTick);
        CampaignEvents.OnBeforeSaveEvent.AddNonSerializedListener(this, _notices.Deliver);
        CampaignEvents.HeroRelationChanged.AddNonSerializedListener(this, OnHeroRelationChanged);
        CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, _startingWanderers.OnNewGameCreated);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, _startingWanderers.OnHourlyTick);
        CampaignEvents.GameMenuOpened.AddNonSerializedListener(this, _partyMemberDialog.OnGameMenuOpened);
        if (HarvestAndProductionCompat.IsWarningPending)
            CampaignEvents.TickEvent.AddNonSerializedListener(this, HarvestAndProductionCompat.OnTick);
    }

    private void OnSessionLaunched(CampaignGameStarter starter)
    {
        _familyDialog.RegisterDialogs(starter);
        _nobleDialog.RegisterDialogs(starter);
        _partyMemberDialog.RegisterDialogs(starter);
        _hireRefusalDialog.RegisterDialogs(starter);
        _partnerDialog.RegisterDialogs(starter);
        _wandererIntroductionDialog.RegisterDialogs(starter);
        _sessionLaunched = true;
    }

    // Save repair: a wanderer held prisoner without a clan crashes vanilla's AI; older versions of the mod could leave one.
    private void OnGameLoaded(CampaignGameStarter starter)
    {
        _contractService.DropLostDepartures();
        RepairWanderers();
    }

    // Only while time runs. Departures first, so their notices go out at once.
    private void OnTick(float dt)
    {
        _contractService.OnTick(dt);
        _notices.Deliver();
    }

    // A wanderer and the leader of his clan have a relation of their own, in every clan. On the next tick: the caller may be in the
    // middle of a list of heroes or a conversation.
    private void OnHeroRelationChanged(Hero hero, Hero otherHero, int relationChange, bool showNotification,
        ChangeRelationAction.ChangeRelationDetail detail, Hero originalHero, Hero originalOtherHero)
    {
        if (relationChange >= 0 || hero == null || otherHero == null) return;
        Hero? wanderer = WorksFor(hero, otherHero) ? hero : WorksFor(otherHero, hero) ? otherHero : null;
        if (wanderer == null || hero.GetRelation(otherHero) >= Balance.Hiring.LeaveRelation) return;
        if (BadRelationRule.GetLimit(wanderer.CompanionOf) is not int limit || hero.GetRelation(otherHero) >= limit) return;
        _contractService.Depart(wanderer, LeaveReasons.BadRelation, inAnger: true, nextTick: true);
    }

    private static bool WorksFor(Hero wanderer, Hero leader) =>
        wanderer.IsWanderer && wanderer.IsAlive && wanderer.CompanionOf != null && wanderer.CompanionOf.Leader == leader;

    private void OnHourlyTick()
    {
        RepairWanderers();
        _contractService.ProcessPendingCleanup();
    }

    internal void RepairWanderers()
    {
        try
        {
            _contractService.RepairClanlessPrisoners();
            _contractService.RepairLimboWanderers();
        }
        catch (Exception e)
        {
            WipLog.Error("Error while repairing wanderers", e);
        }
    }

    internal ContractService Contracts => _contractService;

    internal ServiceNotices Notices => _notices;

    // Null until the campaign runs: vanilla also appoints governors while a new game is still being created.
    internal GovernorService? Governors => _sessionLaunched ? _governorService : null;

    internal bool IsLeaving(Hero hero) => _contractService.IsLeaving(hero);

    // First day of each season, once per season (a load can make day 0 tick twice): reviews.
    private void OnDailyTick()
    {
        try
        {
            GovernorCensus.LogDaily();
            Households.ReuniteFreeCouples();
            if (ServiceRecordsBehavior.Instance?.TryStartSeasonReview() != true) return;
            _contractService.RunSeasonalReview();
            PartyIntegrity.ScanAll("right after the seasonal review");
            _tavernManagement.OnSeasonStart();
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnDailyTick", e);
        }
    }

    private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (party == MobileParty.MainParty && settlement?.IsVillage == true && BEInnsCompat.IsAvailable)
            MarkBEVillageWanderersMet(settlement.Village);

        if (!ShouldProcessSettlementEntry(hero) || settlement == null)
            return;

        try
        {
            if (ClanRules.IsManaged(hero.Clan))
            {
                if (hero.IsLord && CanHire(hero, party, settlement))
                    TryHire(hero, party, settlement);
                _noblePartyService.JoinPartyOnEntry(party, settlement);
            }
            _equipmentService.TryUpgradeCompanionsInSettlement(hero.Clan, settlement, party);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnAfterSettlementEntered", e);
        }
    }

    // A lord leading his own party, at peace with the settlement and not raiding it. Never a rebel clan's (see RebellionsCampaignBehaviorPatch).
    private static bool CanHire(Hero hero, MobileParty party, Settlement settlement) =>
        party != null && party.LeaderHero == hero && party.IsLordParty
        && (hero == hero.Clan.Leader || !ModSettings.OnlyClanLeadersCanHireWanderers)
        && !IsHostileOrRaiding(party, settlement) && !hero.Clan.IsRebelClan;

    // At most one hire (or a married couple) per visit: tavern/settlement wanderers and BE-SI village inn wanderers compete for it.
    private void TryHire(Hero lord, MobileParty party, Settlement settlement)
    {
        Clan clan = lord.Clan;
        List<Hero> pool = [];
        foreach (Hero h in settlement.HeroesWithoutParty)
        {
            if (h.IsWanderer && h.IsAlive && h.Clan == null && !h.IsPlayerCompanion && h.Issue == null
                && EligibilityChecker.IsHireable(h, clan))
                pool.Add(h);
        }

        List<Hero> villagePool = [];
        bool useVillagePool = settlement.IsVillage && ModSettings.RecruitBEVillageWanderers && BEInnsCompat.IsAvailable;
        if (useVillagePool)
        {
            List<Hero> bePool = BEInnsCompat.GetVillageWanderers(settlement.Village);
            for (int i = 0; i < bePool.Count; i++)
            {
                Hero h = bePool[i];
                if (h != null && h.IsWanderer && h.IsAlive && h.Clan == null && !h.IsPlayerCompanion && h.Issue == null
                    && !pool.Contains(h) && EligibilityChecker.IsHireable(h, clan))
                    villagePool.Add(h);
            }
        }

        if (pool.Count == 0 && villagePool.Count == 0) return;

        Hero? hired = _recruitmentService.TryHire(lord, party, settlement, pool, villagePool);
        if (hired == null || !useVillagePool) return;
        if (villagePool.Contains(hired)) BEInnsCompat.RemoveFromPool(settlement.Village, hired);
        Hero? partner = Households.GetHiredPartner(hired);
        if (partner != null) BEInnsCompat.RemoveFromPool(settlement.Village, partner);
    }

    // BE-SI village wanderers are never "met", rendering dark portraits. Mark met on entry.
    private static void MarkBEVillageWanderersMet(Village village)
    {
        List<Hero> pool = BEInnsCompat.GetVillageWanderers(village);
        for (int i = 0; i < pool.Count; i++)
        {
            Hero w = pool[i];
            if (w != null && w.IsAlive && !w.HasMet)
                w.SetHasMet();
        }
    }

    private void OnDailyTickClan(Clan clan)
    {
        if (!ClanRules.IsManaged(clan))
            return;

        try
        {
            ContractService.CountUnpaidWages(clan);
            GovernorService.PayWages(clan);
            _governorService.TryUpdate(clan);
            _noblePartyService.ProcessNoblesInParties(clan);
            _noblePartyService.KeepWanderersReady(clan);
            RejoinParties(clan);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnDailyTickClan", e);
        }
    }

    // A hired wanderer who lost his party joins a clan party with room (not with Hiring Party: he waits for one to visit).
    // Never one who governs a fief or whom an empty fief needs, nor one who waits for his own party.
    private void RejoinParties(Clan clan)
    {
        if (ModSettings.WanderersJoinInPerson) return;

        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        List<Hero> ready = NoblePartyService.GetReadyWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            if (w.PartyBelongedTo != null || w.HeroState != Hero.CharacterStates.Active || !EligibilityChecker.CanRideInParty(w)
                || EligibilityChecker.IsHeld(w) || GovernorRules.IsOnDuty(w) || GovernorRules.IsWantedAsGovernor(w) || ready.Contains(w))
                continue;
            _partyManagementService.AssignWandererToParty(w, clan);
        }
    }

    // A lord, or a hired wanderer with his party: he hires nobody, but others of the clan can join him there.
    private static bool ShouldProcessSettlementEntry(Hero hero) =>
        hero != null
        && hero.Clan != null
        && (hero.IsLord || (hero.IsPartyLeader && ClanRules.IsHiredAiWanderer(hero)))
        && !hero.IsHumanPlayerCharacter
        && hero.Clan != Clan.PlayerClan;

    private static bool IsHostileOrRaiding(MobileParty party, Settlement settlement)
    {
        if (settlement == null || party == null) return true;

        IFaction partyFaction = party.MapFaction;
        IFaction settlementFaction = settlement.MapFaction;
        if (partyFaction != null && settlementFaction != null && partyFaction.IsAtWarWith(settlementFaction))
            return true;

        if (settlement.IsVillage)
        {
            Village.VillageStates state = settlement.Village.VillageState;
            if (state == Village.VillageStates.BeingRaided || state == Village.VillageStates.Looted)
                return true;
        }
        return false;
    }

    internal void RecordEmployedDeath(Hero hero)
    {
        if (hero != null && !_employedDeadWanderers.Contains(hero)) _employedDeadWanderers.Add(hero);
    }

    internal bool DiedWhileEmployed(Hero hero) => _employedDeadWanderers.Contains(hero);

    // Keys: WIP_PendingCleanup (old key, never rename), wip_departures, wip_EmployedDeadWanderers
    public override void SyncData(IDataStore dataStore)
    {
        List<Hero> pending = _contractService.PendingCleanup;
        dataStore.SyncData("WIP_PendingCleanup", ref pending);
        _contractService.PendingCleanup = pending ?? [];

        Dictionary<string, string> departures = _contractService.Departures;
        dataStore.SyncData("wip_departures", ref departures);
        _contractService.Departures = departures ?? [];

        dataStore.SyncData("wip_EmployedDeadWanderers", ref _employedDeadWanderers);
        _employedDeadWanderers ??= [];
    }
}
