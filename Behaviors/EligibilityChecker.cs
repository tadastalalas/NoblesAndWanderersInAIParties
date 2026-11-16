using TaleWorlds.CampaignSystem;
using WanderersInParties.Core;
using WanderersInParties.Data;

namespace WanderersInParties.Behaviors;

internal static class EligibilityChecker
{
    internal static bool IsEligibleWanderer(Hero hero, Clan clan)
    {
        if (hero.IsPregnant && !ModSettings.PartyPregnant)
            return false;

        if (hero.IsChild)
            return false;

        if (hero.IsFemale && ModSettings.PartyGenderWanderer == GenderFilter.MaleOnly) return false;
        else if (!hero.IsFemale && ModSettings.PartyGenderWanderer == GenderFilter.FemaleOnly) return false;

        if (ModSettings.SameCulture && clan != null && hero.Culture != clan.Culture)
            return false;

        return true;
    }

    internal static bool IsEligibleNoble(Hero hero)
    {
        if (hero.IsPregnant && !ModSettings.NoblesPartyPregnant)
            return false;

        if (hero.IsChild)
            return false;

        if (hero.IsFemale && ModSettings.PartyGenderNoble == GenderFilter.MaleOnly) return false;
        else if (!hero.IsFemale && ModSettings.PartyGenderNoble == GenderFilter.FemaleOnly) return false;

        return true;
    }

    internal static bool CanTransferHero(Hero hero)
    {
        if (hero.PartyBelongedTo == null)
            return true;

        return hero.PartyBelongedTo.MapEvent == null
            && hero.PartyBelongedTo.SiegeEvent == null;
    }
}
