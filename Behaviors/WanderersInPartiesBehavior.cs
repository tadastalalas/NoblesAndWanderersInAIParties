using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI lords hire wanderers on settlement entry, starting wanderers on a new campaign, daily noble/wanderer party upkeep, tavern spawns, family/noble/party-member dialogues, MCM cleanup buttons | gate: always (each part gated by its own setting)
public class WanderersInPartiesBehavior : CampaignBehaviorBase
{
    private readonly RecruitmentService _recruitmentService;
    private readonly PartyManagementService _partyManagementService;
    private readonly EquipmentService _equipmentService;
    private readonly TavernManagementService _tavernManagement;
    private readonly NoblePromotionService _noblePromotionService;
    private readonly SettlementLocationService _settlementLocationService;
    private readonly StartingWanderersService _startingWanderers;

    private readonly FamilyDialogHandler _familyDialog;
    private readonly NoblePromotionDialogHandler _nobleDialog;
    private readonly PartyMemberDialogHandler _partyMemberDialog;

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
        _noblePromotionService = new NoblePromotionService(_partyManagementService, _equipmentService);
        _settlementLocationService = new SettlementLocationService();
        _startingWanderers = new StartingWanderersService(_equipmentService);

        _familyDialog = new FamilyDialogHandler();
        _nobleDialog = new NoblePromotionDialogHandler();
        _partyMemberDialog = new PartyMemberDialogHandler();

        ModSettings.SetMcmButtons(_tavernManagement.RefreshAllTavernWanderers, _tavernManagement.ClearExcessWanderers);
    }

    public override void RegisterEvents()
    {
        CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
        CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, _tavernManagement.OnDailyTickSettlement);
        CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, _tavernManagement.OnGameLoaded);
        CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, _tavernManagement.OnNewGameCreated);
        CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, _tavernManagement.OnDailyTick);
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, _settlementLocationService.OnSettlementEntered);
        CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, _settlementLocationService.OnSettlementLeft);
        CampaignEvents.BeforeHeroKilledEvent.AddNonSerializedListener(this, _noblePromotionService.OnBeforeHeroKilled);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, _noblePromotionService.ProcessPendingCleanup);
        CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, _startingWanderers.OnNewGameCreated);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, _startingWanderers.OnHourlyTick);
        CampaignEvents.GameMenuOpened.AddNonSerializedListener(this, _partyMemberDialog.OnGameMenuOpened);
    }

    private void OnSessionLaunched(CampaignGameStarter starter)
    {
        _familyDialog.RegisterDialogs(starter);
        _nobleDialog.RegisterDialogs(starter);
        _partyMemberDialog.RegisterDialogs(starter);
    }

    private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (party == MobileParty.MainParty && settlement?.IsVillage == true && BEInnsCompat.IsAvailable)
            MarkBEVillageWanderersMet(settlement.Village);

        if (!ShouldProcessSettlementEntry(hero))
            return;

        try
        {
            bool canHire = ModSettings.RecruitmentProbability > 0
                           && (hero == hero.Clan.Leader || !ModSettings.OnlyClanLeadersCanHireWanderers)
                           && !IsHostileOrRaiding(party, settlement);

            if (canHire)
            {
                // Same-culture wanderers first, original order kept inside each group.
                List<Hero> wanderers = [];
                List<Hero> otherCulture = [];
                foreach (Hero h in settlement.HeroesWithoutParty)
                {
                    if (!(h.IsWanderer
                          && h.Clan == null
                          && h.Issue == null
                          && EligibilityChecker.IsEligibleWanderer(h, hero.Clan)))
                        continue;

                    if (h.Culture == hero.Clan.Culture) wanderers.Add(h);
                    else otherCulture.Add(h);
                }
                wanderers.AddRange(otherCulture);

                _recruitmentService.TryRecruitWanderersForClan(hero.Clan, wanderers, settlement, party);
            }

            if (canHire
                && settlement.IsVillage
                && ModSettings.RecruitBEVillageWanderers
                && BEInnsCompat.IsAvailable)
            {
                Village village = settlement.Village;

                List<Hero> bePool = BEInnsCompat.GetVillageWanderers(village);
                if (bePool.Count > 0)
                {
                    // Same-culture wanderers first, original order kept inside each group.
                    List<Hero> beWanderers = [];
                    List<Hero> beOtherCulture = [];
                    for (int i = 0; i < bePool.Count; i++)
                    {
                        Hero h = bePool[i];
                        if (!(h != null
                              && h.IsWanderer
                              && h.Clan == null
                              && !h.IsPlayerCompanion
                              && h.Issue == null
                              && EligibilityChecker.IsEligibleWanderer(h, hero.Clan)))
                            continue;

                        if (h.Culture == hero.Clan.Culture) beWanderers.Add(h);
                        else beOtherCulture.Add(h);
                    }
                    beWanderers.AddRange(beOtherCulture);

                    if (beWanderers.Count > 0)
                    {
                        _recruitmentService.TryRecruitWanderersForClan(hero.Clan, beWanderers, settlement, party);

                        for (int i = 0; i < beWanderers.Count; i++)
                        {
                            Hero w = beWanderers[i];
                            if (w.Clan == hero.Clan || w.CompanionOf == hero.Clan)
                            {
                                BEInnsCompat.RemoveFromPool(village, w);
                            }
                        }
                    }
                }
            }
            _noblePromotionService.JoinPartyOnEntry(party, settlement);
            _equipmentService.TryUpgradeCompanionsInSettlement(hero.Clan, settlement, party);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnAfterSettlementEntered", e);
        }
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
        if (!ShouldProcessClan(clan))
            return;

        try
        {
            _noblePromotionService.ProcessNoblesInParties(clan);
            _noblePromotionService.ProcessWandererPromotions(clan);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnDailyTickClan", e);
        }
    }

    private static bool ShouldProcessClan(Clan clan) =>
        clan != null && clan != Clan.PlayerClan && !clan.IsBanditFaction && !clan.IsEliminated;

    private static bool ShouldProcessSettlementEntry(Hero hero) =>
        hero != null
        && hero.Clan != null
        && hero.IsLord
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

    // Keys: WIP_PendingCleanup (old key, never rename), wip_EmployedDeadWanderers
    public override void SyncData(IDataStore dataStore)
    {
        List<Hero> pending = _noblePromotionService.PendingCleanup;
        dataStore.SyncData("WIP_PendingCleanup", ref pending);
        _noblePromotionService.PendingCleanup = pending ?? [];

        dataStore.SyncData("wip_EmployedDeadWanderers", ref _employedDeadWanderers);
        _employedDeadWanderers ??= [];
    }
}
