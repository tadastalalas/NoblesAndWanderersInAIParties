using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Models;

namespace WanderersInParties.Services
{
    public class RecruitmentService
    {
        private readonly MCMSettings _settings;
        private readonly PartyManagementService _partyManagement;
        private readonly EquipmentService _equipmentService;

        public RecruitmentService(
            MCMSettings settings,
            PartyManagementService partyManagement,
            EquipmentService equipmentService)
        {
            _settings = settings;
            _partyManagement = partyManagement;
            _equipmentService = equipmentService;
        }

        public void TryRecruitWanderersForClan(Clan clan, IEnumerable<Hero> availableWanderers, Settlement settlement)
        {
            if (!CanRecruitForClan(clan))
                return;

            var recruitmentContext = new RecruitmentContext(clan, _settings);
            
            foreach (var wanderer in availableWanderers)
            {
                if (recruitmentContext.HasReachedLimit())
                    break;

                if (ShouldRecruitWanderer(wanderer, recruitmentContext))
                {
                    RecruitWanderer(wanderer, clan, recruitmentContext, settlement);
                }
            }
        }

        private bool CanRecruitForClan(Clan clan)
        {
            return _settings.RecruitmentProbability > 0 
                && _settings.MaxWanderersClan > 0;
        }

        private bool ShouldRecruitWanderer(Hero wanderer, RecruitmentContext context)
        {
            return MBRandom.RandomFloat < _settings.RecruitmentProbability
                && context.CanAffordWanderer(wanderer);
        }

        private void RecruitWanderer(Hero wanderer, Clan clan, RecruitmentContext context, Settlement settlement)
        {
            int cost = context.CalculateRecruitmentCost(wanderer);
            clan.Leader.Gold -= cost;

            _partyManagement.AssignWandererToParty(wanderer, clan);

            if (_settings.TroopKit)
            {
                _equipmentService.GiveTroopKit(wanderer, clan);
            }

            context.IncrementRecruitedCount();

            if (_settings.ShowRecruitmentMessages)
            {
                ShowRecruitmentMessage(clan.Leader, wanderer, settlement);
            }
        }

        private void ShowRecruitmentMessage(Hero lord, Hero wanderer, Settlement settlement)
        {
            TextObject noSettlementText = new TextObject("an unknown location");
            Settlement currentSettlement = settlement;

            InformationManager.DisplayMessage(
                new InformationMessage(
                    new TextObject("{=wp_recruit_message}{LORD} hired {WANDERER} in {SETTLEMENT}.")
                        .SetTextVariable("LORD", lord.Name)
                        .SetTextVariable("WANDERER", wanderer.Name)
                        .SetTextVariable("SETTLEMENT", currentSettlement != null ? currentSettlement.Name : noSettlementText)
                        .ToString()
                )
            );
        }
    }
}