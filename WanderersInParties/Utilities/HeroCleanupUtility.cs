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
        public static void CleanupHeroRoles(Hero hero, MCMSettings settings)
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
                ShowFiringMessage(clanName, wandererName);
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

        private static void ShowFiringMessage(string clanName, string wandererName)
        {
            InformationManager.DisplayMessage(
                new InformationMessage(
                    new TextObject("{=wp_firing_message}{CLAN} fired {WANDERER}")
                        .SetTextVariable("CLAN", clanName)
                        .SetTextVariable("WANDERER", wandererName)
                        .ToString()
                )
            );
        }

        public static void CleanupBuggedWanderers(MCMSettings settings)
        {
            int cleaned = 0;

            var buggedWanderers = Hero.AllAliveHeroes
                .Where(h => h.IsWanderer
                    && h.Clan != null
                    && h.Clan != Clan.PlayerClan
                    && h.PartyBelongedTo == null
                    && h.GovernorOf == null)
                .ToList();

            foreach (var hero in buggedWanderers)
            {
                if (settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"[WIP] Removing {hero.Name} from {hero.Clan.Name}")
                    );
                }

                if (hero.CompanionOf != null)
                {
                    hero.CompanionOf = null;
                }

                hero.Clan = null;
                cleaned++;
            }

            InformationManager.DisplayMessage(
                new InformationMessage(
                    new TextObject("{=wp_cleanup_done}Cleaned {COUNT} bugged wanderers.")
                        .SetTextVariable("COUNT", cleaned)
                        .ToString()
                )
            );
        }
    }
}