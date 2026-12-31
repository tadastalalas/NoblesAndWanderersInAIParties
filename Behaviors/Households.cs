using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Compat;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Married wanderers stay together: hired, sent home and raised to the nobility both or nobody; one married to a noble of his clan stays | gate: always (the game itself never marries wanderers, Bellum Civile does)
// Read from the game each time, never saved: a divorce or a death ends it at once. Children under age belong to Bellum Civile.
internal static class Households
{
    // The spouse who works for the same clan as a wanderer.
    internal static Hero? GetHiredPartner(Hero hero)
    {
        Hero? spouse = hero.Spouse;
        return hero.CompanionOf != null && spouse != null && spouse.IsAlive && spouse.IsWanderer && spouse.CompanionOf == hero.CompanionOf
            ? spouse : null;
    }

    // The spouse who is a free wanderer, too, wherever he is.
    internal static Hero? GetFreePartner(Hero hero) => hero.Clan == null ? GetFreeSpouse(hero) : null;

    // The town where the spouse who has left already waits: whoever follows goes there.
    internal static Settlement? GetTownOfFreeSpouse(Hero hero)
    {
        Settlement? town = GetFreeSpouse(hero)?.CurrentSettlement;
        return town != null && town.IsTown && !town.IsUnderSiege ? town : null;
    }

    private static Hero? GetFreeSpouse(Hero hero)
    {
        Hero? spouse = hero.Spouse;
        return spouse != null && spouse.IsAlive && spouse.IsWanderer && spouse.Clan == null ? spouse : null;
    }

    internal static bool IsMarriedToNoble(Hero wanderer)
    {
        Hero? spouse = wanderer.Spouse;
        return wanderer.CompanionOf != null && spouse != null && spouse.IsAlive && spouse.IsLord && spouse.Clan == wanderer.CompanionOf;
    }

    // A lord only because his parents work for the clan: he takes no place among its nobles.
    internal static bool IsChildOfHired(Hero hero) => WorksFor(hero.Father, hero.Clan) || WorksFor(hero.Mother, hero.Clan);

    private static bool WorksFor(Hero? hero, Clan? clan) =>
        hero != null && clan != null && hero.IsAlive && hero.IsWanderer && hero.CompanionOf == clan;

    // A free wanderer with a spouse or children, also with a child who has yet to come: never moved or removed alone.
    internal static bool HasFreeFamily(Hero hero) =>
        GetFreePartner(hero) != null || BellumCompat.GetFreeFamily(hero).Count > 0 || BellumCompat.IsFamilyPending(hero);

    // A free wanderer who can be hired now, together with his partner if he has one. Not while a grown-up of the family would stay behind.
    internal static bool CanBeHired(Hero hero)
    {
        Hero? partner = GetFreePartner(hero);
        if (IsStillLeaving(hero) || (partner != null && (IsStillLeaving(partner) || !IsReadyBeside(partner, hero)))) return false;

        List<Hero> family = BellumCompat.GetFreeFamily(hero);
        for (int i = 0; i < family.Count; i++)
        {
            if (family[i] != partner && !family[i].IsChild) return false;
        }
        return true;
    }

    // Out of his clan, but the other mods don't know it yet, or Bellum Civile still brings his family together.
    private static bool IsStillLeaving(Hero hero) => ServiceNotices.IsLeaveUntold(hero) || BellumCompat.IsFamilyPending(hero);

    // Daily: a free couple in two towns (sent home one by one by an older version) meets in one of them, never out of or into the
    // settlement the player is in. Bellum Civile moves the families it knows.
    internal static void ReuniteFreeCouples()
    {
        Settlement? playerSettlement = Hero.MainHero?.CurrentSettlement;
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero hero = heroes[i];
            if (!hero.IsWanderer || GetFreePartner(hero) == null || !CanTravel(hero)) continue;

            Settlement? town = GetTownOfFreeSpouse(hero);
            if (town == null || town == hero.CurrentSettlement || town == playerSettlement || hero.CurrentSettlement == playerSettlement
                || BellumCompat.GetFreeFamily(hero).Count > 0)
                continue;

            LeaveSettlementAction.ApplyForCharacterOnly(hero);
            EnterSettlementAction.ApplyForCharacterOnly(hero, town);
            if (WipLog.IsDebugEnabled) WipLog.Debug($"{hero.Name} moves to {hero.Spouse.Name} in {town.Name}.");
        }
    }

    private static bool CanTravel(Hero hero) =>
        hero.IsActive && hero.CurrentSettlement != null && !hero.CurrentSettlement.IsUnderSiege && hero.PartyBelongedTo == null
        && hero.Issue == null && !EligibilityChecker.IsHeld(hero);

    private static bool IsReadyBeside(Hero partner, Hero hero) =>
        partner.IsActive && !partner.IsChild && !partner.IsPregnant && partner.Issue == null
        && partner.PartyBelongedTo == null && !EligibilityChecker.IsHeld(partner)
        && partner.CurrentSettlement != null && partner.CurrentSettlement == hero.CurrentSettlement;
}
