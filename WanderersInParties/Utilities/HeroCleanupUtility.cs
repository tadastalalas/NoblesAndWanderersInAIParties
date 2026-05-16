using System.Linq;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WanderersInParties.Utilities
{
    public static class HeroCleanupUtility
    {
        public static void CleanupHeroRoles(Hero hero, MCMSettings settings, Settlement settlement)
        {
            string wandererName = hero?.Name?.ToString();
            string clanName = hero?.Clan?.Name?.ToString();

            RemoveFromGovernor(hero);
            RemoveFromParty(hero);
            RemoveCompanionStatus(hero);
            EnsureBornSettlement(hero);
            RemoveFromClan(hero);

            if (settings?.ShowFiringMessages == true 
                && !string.IsNullOrEmpty(wandererName) 
                && !string.IsNullOrEmpty(clanName))
            {
                ShowFiringMessage(clanName, wandererName, settlement);
            }
        }

        private static void RemoveFromGovernor(Hero hero)
        {
            if (hero.GovernorOf != null)
            {
                ChangeGovernorAction.RemoveGovernorOf(hero);
            }
        }

        private static void RemoveFromParty(Hero hero)
        {
            if (hero.PartyBelongedTo == null)
                return;

            MobileParty party = hero.PartyBelongedTo;

            if (party.Army?.LeaderParty == party)
            {
                DisbandArmyAction.ApplyByUnknownReason(party.Army);
            }

            party.Army = null;

            if (party.Party.IsActive && party.Party.LeaderHero == hero)
            {
                DisbandPartyAction.StartDisband(party);
                party.Party.SetCustomOwner(null);
                DestroyPartyAction.Apply(null, party);
            }
            else if (party.IsActive)
            {
                party.MemberRoster.RemoveTroop(hero.CharacterObject);
            }
        }

        private static void RemoveCompanionStatus(Hero hero)
        {
            if (hero.CompanionOf != null)
            {
                hero.CompanionOf = null;
            }
        }

        private static void EnsureBornSettlement(Hero hero)
        {
            hero.BornSettlement ??= SettlementHelper.FindRandomSettlement(x => x.IsTown);
        }

        private static void RemoveFromClan(Hero hero)
        {
            hero.Clan = null;
        }

        private static void ShowFiringMessage(string clanName, string wandererName, Settlement settlement)
        {
            TextObject noSettlementText = new TextObject("an unknown location");
            Settlement currentSettlement = settlement;

            InformationManager.DisplayMessage(
                new InformationMessage(
                    new TextObject("{=wp_firing_message}{CLAN} fired {WANDERER} in {SETTLEMENT}.")
                        .SetTextVariable("CLAN", clanName)
                        .SetTextVariable("WANDERER", wandererName)
                        .SetTextVariable("SETTLEMENT", currentSettlement != null ? currentSettlement.Name : noSettlementText)
                        .ToString()
                )
            );
        }
    }
}