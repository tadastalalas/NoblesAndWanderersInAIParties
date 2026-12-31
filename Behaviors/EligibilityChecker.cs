using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Data;

namespace WanderersInParties.Behaviors;

internal static class EligibilityChecker
{
    // AI hiring: adults only, never pregnant, own culture with Hire Same Culture Only, the gender of Eligible Wanderer Gender,
    // nobody whose family would stay behind. The partner who comes along needs neither the culture nor the gender.
    internal static bool IsHireable(Hero hero, Clan clan) =>
        !hero.IsChild && !hero.IsPregnant && (!ModSettings.SameCulture || hero.Culture == clan.Culture)
        && MatchesGender(ModSettings.PartyGenderWanderer, hero.IsFemale)
        && Households.CanBeHired(hero);

    internal static bool MatchesGender(GenderFilter filter, bool isFemale) =>
        filter == GenderFilter.Any || (filter == GenderFilter.FemaleOnly) == isFemale;

    // A hired wanderer (re)joining a clan party: adults only, not while pregnant.
    internal static bool CanRideInParty(Hero hero) => !hero.IsChild && !hero.IsPregnant;

    // Held in a prison while still Active, or a Bellum Civile hostage: never moved or promoted.
    internal static bool IsHeld(Hero hero) => hero.PartyBelongedToAsPrisoner != null || BellumCompat.IsHostage(hero);

    // A rider of his clan's party who can be called out of it: not its leader, no party role, no governor, and the party
    // is not fighting, chasing or on the open sea.
    internal static bool IsIdleRider(Hero hero, Clan clan)
    {
        MobileParty? party = hero.PartyBelongedTo;
        return party != null && party.IsActive && party.LeaderHero != null && party.LeaderHero != hero && party.LeaderHero.Clan == clan
            && party.MapEvent == null && party.SiegeEvent == null && party.ShortTermBehavior != AiBehavior.EngageParty
            && (!party.IsCurrentlyAtSea || party.CurrentSettlement != null)
            && hero.GovernorOf == null && !HireReasons.HoldsPartyRole(hero);
    }

    internal static bool CanTransferHero(Hero hero)
    {
        if (hero.PartyBelongedTo == null)
            return true;

        return hero.PartyBelongedTo.MapEvent == null
            && hero.PartyBelongedTo.SiegeEvent == null;
    }
}
