using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace WanderersInParties.Utilities
{
    public static class EligibilityChecker
    {
        public static bool IsEligibleWanderer(Hero hero, Clan clan, MCMSettings settings)
        {
            if (hero.IsPregnant && !settings.PartyPregnant)
                return false;

            if (hero.IsChild)
                return false;

            if (settings.SameCulture && clan != null && hero.Culture != clan.Culture)
                return false;

            return true;
        }

        public static bool IsEligibleNoble(Hero hero, MCMSettings settings)
        {
            if (hero.IsPregnant && !settings.NoblesPartyPregnant)
                return false;

            if (hero.IsChild)
                return false;

            return true;
        }

        public static bool CanTransferHero(Hero hero)
        {
            if (hero.PartyBelongedTo == null)
                return true;

            return hero.PartyBelongedTo.MapEvent == null 
                && hero.PartyBelongedTo.SiegeEvent == null;
        }
    }
}