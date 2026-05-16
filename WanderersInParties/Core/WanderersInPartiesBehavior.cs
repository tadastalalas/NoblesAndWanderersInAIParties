using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Compatibility;
using WanderersInParties.Dialog;
using WanderersInParties.Services;
using WanderersInParties.Utilities;

namespace WanderersInParties.Core
{
    internal class WanderersInPartiesBehavior : CampaignBehaviorBase
    {
        private readonly MCMSettings _settings;
        private readonly RecruitmentService _recruitmentService;
        private readonly PartyManagementService _partyManagement;
        private readonly EquipmentService _equipmentService;
        private readonly TavernManagementService _tavernManagement;
        private readonly NoblePromotionService _noblePromotion;
        private readonly SettlementLocationService _settlementLocation;
        
        private readonly FamilyDialogHandler _familyDialog;
        private readonly NoblePromotionDialogHandler _nobleDialog;
        private readonly PartyMemberDialogHandler _partyMemberDialog;

        public WanderersInPartiesBehavior()
        {
            _settings = MCMSettings.Instance;
            
            _partyManagement = new PartyManagementService(_settings);
            _equipmentService = new EquipmentService(_settings);
            _recruitmentService = new RecruitmentService(_settings, _partyManagement, _equipmentService);
            _tavernManagement = new TavernManagementService(_settings);
            _noblePromotion = new NoblePromotionService(_settings, _partyManagement);
            _settlementLocation = new SettlementLocationService(_settings);
            
            _familyDialog = new FamilyDialogHandler(_settings);
            _nobleDialog = new NoblePromotionDialogHandler(_settings);
            _partyMemberDialog = new PartyMemberDialogHandler();

            _settings.RefreshWanderers = _tavernManagement.RefreshAllTavernWanderers;
            _settings.ClearWanderers = _tavernManagement.ClearExcessWanderers;
        }

        public override void RegisterEvents()
        {
            CampaignEvents.DailyTickClanEvent.AddNonSerializedListener(this, OnDailyTickClan);
            CampaignEvents.AfterSettlementEntered.AddNonSerializedListener(this, OnAfterSettlementEntered);
            CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
            CampaignEvents.DailyTickSettlementEvent.AddNonSerializedListener(this, _tavernManagement.OnDailyTickSettlement);
            CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, _tavernManagement.OnGameLoaded);
            CampaignEvents.OnNewGameCreatedEvent.AddNonSerializedListener(this, _tavernManagement.OnGameLoaded);
            CampaignEvents.SettlementEntered.AddNonSerializedListener(this, _settlementLocation.OnSettlementEntered);
            CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, _settlementLocation.OnSettlementLeft);
            CampaignEvents.BeforeHeroKilledEvent.AddNonSerializedListener(this, _noblePromotion.OnBeforeHeroKilled);
        }

        private void OnSessionLaunched(CampaignGameStarter starter)
        {
            _familyDialog.RegisterDialogs(starter);
            _nobleDialog.RegisterDialogs(starter);
            _partyMemberDialog.RegisterDialogs(starter);
        }

        private void OnAfterSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
        {
            if (!ShouldProcessSettlementEntry(hero))
                return;

            try
            {
                if (hero == hero.Clan.Leader && _settings.RecruitmentProbability > 0)
                {
                    var wanderers = settlement.HeroesWithoutParty
                        .Where(h => h.IsWanderer
                            && h.Clan == null
                            && EligibilityChecker.IsEligibleWanderer(h, hero.Clan, _settings))
                        .OrderByDescending(h => h.Culture == hero.Clan.Culture)
                        .ToList();

                    _recruitmentService.TryRecruitWanderersForClan(hero.Clan, wanderers, settlement);

                    if (settlement.IsVillage && BEInnsCompat.IsAvailable)
                    {
                        var village = settlement.Village;
                        foreach (var w in wanderers)
                        {
                            if (w.Clan == hero.Clan || w.CompanionOf == hero.Clan)
                                BEInnsCompat.RemoveFromPool(village, w);
                        }
                    }
                }

                if (settlement.IsVillage
                    && hero == hero.Clan.Leader
                    && _settings.RecruitmentProbability > 0
                    && _settings.RecruitBEVillageWanderers
                    && BEInnsCompat.IsAvailable
                    && !IsHostileOrRaiding(party, settlement))
                {
                    var village = settlement.Village;

                    var bePool = BEInnsCompat.GetVillageWanderers(village);
                    if (bePool.Count > 0)
                    {
                        var beWanderers = bePool
                            .Where(h => h != null
                                && h.IsWanderer
                                && h.Clan == null
                                && !h.IsPlayerCompanion
                                && EligibilityChecker.IsEligibleWanderer(h, hero.Clan, _settings))
                            .OrderByDescending(h => h.Culture == hero.Clan.Culture)
                            .ToList();

                        if (beWanderers.Count > 0)
                        {
                            _recruitmentService.TryRecruitWanderersForClan(hero.Clan, beWanderers, settlement);

                            for (int i = 0; i < beWanderers.Count; i++)
                            {
                                var w = beWanderers[i];
                                if (w.Clan == hero.Clan || w.CompanionOf == hero.Clan)
                                {
                                    BEInnsCompat.RemoveFromPool(village, w);
                                }
                            }
                        }
                    }
                }

                _equipmentService.TryUpgradeCompanionsInSettlement(hero.Clan, settlement, party);
            }
            catch (Exception e)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] Error in OnAfterSettlementEntered: {e.Message}")
                );
            }
        }

        private void OnDailyTickClan(Clan clan)
        {
            if (!ShouldProcessClan(clan))
                return;

            try
            {
                _noblePromotion.ProcessNoblesInParties(clan);
                _noblePromotion.ProcessWandererPromotions(clan);
            }
            catch (Exception e)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] Error in OnDailyTickClan: {e.Message}")
                );
            }
        }

        private bool ShouldProcessClan(Clan clan)
        {
            return clan != null && clan != Clan.PlayerClan && !clan.IsBanditFaction;
        }

        private bool ShouldProcessSettlementEntry(Hero hero)
        {
            return hero != null 
                && hero.Clan != null 
                && hero.IsLord 
                && !hero.IsHumanPlayerCharacter 
                && hero.Clan != Clan.PlayerClan;
        }

        private static bool IsHostileOrRaiding(MobileParty party, Settlement settlement)
        {
            if (settlement == null || party == null) return true;

            // Hostile faction check
            var partyFaction = party.MapFaction;
            var settlementFaction = settlement.MapFaction;
            if (partyFaction != null && settlementFaction != null
                && partyFaction.IsAtWarWith(settlementFaction))
            {
                return true;
            }

            // Raid state check
            if (settlement.IsVillage)
            {
                var state = settlement.Village.VillageState;
                if (state == Village.VillageStates.BeingRaided
                    || state == Village.VillageStates.Looted)
                {
                    return true;
                }
            }

            return false;
        }

        public static void CleanupHeroRoles(Hero hero)
        {
            HeroCleanupUtility.CleanupHeroRoles(hero, MCMSettings.Instance, null);
        }

        public static void CleanupHeroRoles(Hero hero, Settlement settlement)
        {
            HeroCleanupUtility.CleanupHeroRoles(hero, MCMSettings.Instance, settlement);
        }

        public override void SyncData(IDataStore dataStore)
        {
        }
    }
}