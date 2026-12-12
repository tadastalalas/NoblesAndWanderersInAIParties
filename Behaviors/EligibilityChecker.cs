using TaleWorlds.CampaignSystem;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

internal static class EligibilityChecker
{
    // AI hiring: adults only, never pregnant, own culture with Hire Same Culture Only.
    internal static bool IsHireable(Hero hero, Clan clan) =>
        !hero.IsChild && !hero.IsPregnant && (!ModSettings.SameCulture || hero.Culture == clan.Culture);

    // A hired wanderer (re)joining a clan party: adults only, not while pregnant.
    internal static bool CanRideInParty(Hero hero) => !hero.IsChild && !hero.IsPregnant;

    internal static bool CanTransferHero(Hero hero)
    {
        if (hero.PartyBelongedTo == null)
            return true;

        return hero.PartyBelongedTo.MapEvent == null
            && hero.PartyBelongedTo.SiegeEvent == null;
    }
}
