using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Utilities;

namespace WanderersInParties.Services
{
    public class PartyManagementService
    {
        private readonly MCMSettings _settings;
        private readonly PartySelector _partySelector;

        public PartyManagementService(MCMSettings settings)
        {
            _settings = settings;
            _partySelector = new PartySelector(settings);
        }

        public void AssignWandererToParty(Hero wanderer, Clan clan)
        {
            var originalClan = wanderer.Clan;
            var originalCompanionOf = wanderer.CompanionOf;

            AssignToClan(wanderer, clan);

            var targetParty = _partySelector.SelectBestPartyForHero(wanderer, clan);

            if (targetParty == null)
            {
                RevertClanAssignment(wanderer, originalClan, originalCompanionOf);
                HandleNoPartyAvailable(wanderer);
                return;
            }

            AddHeroToParty(wanderer, targetParty);
            TryPromoteToPartyLeader(wanderer, targetParty);
        }

        private void AssignToClan(Hero wanderer, Clan clan)
        {
            if (wanderer.Clan != clan)
            {
                wanderer.Clan = clan;
                wanderer.CompanionOf = clan;
                wanderer.UpdateHomeSettlement();
            }
        }

        private void RevertClanAssignment(Hero wanderer, Clan originalClan, Clan originalCompanionOf)
        {
            wanderer.Clan = originalClan;
            wanderer.CompanionOf = originalCompanionOf;

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] No party found for {wanderer.Name}, reverting clan assignment")
                );
            }
        }

        private void HandleNoPartyAvailable(Hero wanderer)
        {
            if (_settings.FireNoParty && wanderer.IsWanderer && CanTransferHero(wanderer))
            {
                WanderersInPartiesBehavior.CleanupHeroRoles(wanderer);
            }
        }

        private void AddHeroToParty(Hero wanderer, MobileParty party)
        {
            if (!party.MemberRoster.Contains(wanderer.CharacterObject))
            {
                party.AddElementToMemberRoster(wanderer.CharacterObject, 1);

                if (_settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"{wanderer.Name} joined the: {party.Name}")
                    );
                }
            }
        }

        private void TryPromoteToPartyLeader(Hero wanderer, MobileParty party)
        {
            if (_settings.NoblesPartySwap == 0 || party.LeaderHero.IsClanLeader)
                return;

            bool canLead = wanderer.IsLord || (_settings.LeadParty && wanderer.IsWanderer);
            if (!canLead)
                return;

            if (ShouldBecomeLeader(wanderer, party))
            {
                party.ChangePartyLeader(wanderer);

                if (_settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"{wanderer.Name} became new leader of: {party.Name}")
                    );
                }
            }
        }

        private bool ShouldBecomeLeader(Hero candidate, MobileParty party)
        {
            var currentLeader = party.LeaderHero;

            if (candidate.IsClanLeader)
                return true;

            if (_settings.NoblesPartySwap == 2)
            {
                return HasBetterCommanderSkill(candidate, currentLeader);
            }

            if (_settings.NoblesPartySwap == 3)
            {
                return IsOlderOrBetterCommander(candidate, currentLeader);
            }

            return false;
        }

        private bool HasBetterCommanderSkill(Hero candidate, Hero current)
        {
            int candidateSkill = candidate.GetTraitLevel(DefaultTraits.Commander);
            int currentSkill = current.GetTraitLevel(DefaultTraits.Commander);

            return candidateSkill > currentSkill 
                || (candidateSkill == currentSkill && candidate.Age > current.Age);
        }

        private bool IsOlderOrBetterCommander(Hero candidate, Hero current)
        {
            return candidate.Age > current.Age
                || (candidate.Age == current.Age && 
                    candidate.GetTraitLevel(DefaultTraits.Commander) > current.GetTraitLevel(DefaultTraits.Commander));
        }

        private bool CanTransferHero(Hero hero)
        {
            if (hero.PartyBelongedTo == null)
                return true;

            return hero.PartyBelongedTo.MapEvent == null 
                && hero.PartyBelongedTo.SiegeEvent == null;
        }
    }
}