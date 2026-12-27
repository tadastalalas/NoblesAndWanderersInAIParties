using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// Who may govern a fief of an AI clan, and who must stay there. Read-only; all false with AI Clans Appoint Proper Governors off.
internal static class GovernorRules
{
    internal static bool IsActiveFor(Clan? clan) => ModSettings.AiGovernors && ClanRules.IsManaged(clan);

    // Has a governor, or one is on his way (not a wanderer who left the clan meanwhile).
    internal static bool IsFilled(Town town)
    {
        if (town.Governor != null) return true;

        MBReadOnlyList<Hero> heroes = town.OwnerClan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i].IsTraveling && TravelsAsGovernorTo(heroes[i]) == town.Settlement
                && WanderersInPartiesBehavior.Instance?.IsLeaving(heroes[i]) != true)
                return true;
        }
        return false;
    }

    internal static bool IsSafe(Town town)
    {
        Settlement settlement = town.Settlement;
        return !settlement.IsUnderSiege && !settlement.IsUnderRaid && settlement.Party.MapEvent == null;
    }

    private static Settlement? TravelsAsGovernorTo(Hero hero)
    {
        ITeleportationCampaignBehavior? teleportation = Campaign.Current.GetCampaignBehavior<ITeleportationCampaignBehavior>();
        return teleportation != null
               && teleportation.GetTargetOfTeleportingHero(hero, out bool isGovernor, out _, out IMapPoint target) && isGovernor
            ? target as Settlement
            : null;
    }

    // Governs a fief of an AI clan or is on his way to one, and the settings still allow it.
    internal static bool IsOnDuty(Hero hero) =>
        IsActiveFor(hero.Clan)
        && (!hero.IsWanderer || ModSettings.WandererGovernors)
        && (hero.GovernorOf != null || (hero.IsTraveling && TravelsAsGovernorTo(hero) != null));

    // A lord of the clan (its leader only when he can't fight), or a wanderer it hired.
    internal static bool CanGovernFor(Hero hero, Clan clan) =>
        (hero.IsLord
            ? hero.Clan == clan && (clan.Leader != hero || hero.IsNoncombatant)
            : hero.IsWanderer && hero.CompanionOf == clan && ModSettings.WandererGovernors)
        && Campaign.Current.Models.ClanPoliticsModel.CanHeroBeGovernor(hero)
        && !EligibilityChecker.IsHeld(hero)
        && WanderersInPartiesBehavior.Instance?.IsLeaving(hero) != true;

    internal static bool IsFreeCandidate(Hero hero, Clan clan) =>
        hero.PartyBelongedTo == null && hero.GovernorOf == null && CanGovernFor(hero, clan);

    // Free, and an empty fief of his clan could use him: he doesn't join a party.
    internal static bool IsWantedAsGovernor(Hero hero)
    {
        Clan? clan = hero.Clan;
        if (clan == null || !IsActiveFor(clan) || !IsFreeCandidate(hero, clan)) return false;

        MBReadOnlyList<Town> fiefs = clan.Fiefs;
        for (int i = 0; i < fiefs.Count; i++)
        {
            if (IsOpen(fiefs[i]) && GovernorScore.IsUseful(hero, fiefs[i])) return true;
        }
        return false;
    }

    // He leads no party of his own: a fief would lose or miss its governor. False when enough others could do it, and always
    // while the clan has no war party.
    internal static bool IsNeededInFief(Hero hero)
    {
        Clan? clan = hero.Clan;
        if (clan == null || clan.Leader == hero || clan.WarPartyComponents.Count == 0 || !IsActiveFor(clan)) return false;

        MBReadOnlyList<Town> fiefs = clan.Fiefs;
        Town? post = hero.GovernorOf;
        if (post == null && !IsFreeCandidate(hero, clan)) return false;
        if (post != null && (post.OwnerClan != clan || !GovernorScore.IsUseful(hero, post))) return false;

        // With a post: one more fief to fill once he leaves it.
        int open = post != null ? 1 : 0;
        for (int i = 0; i < fiefs.Count; i++)
        {
            if (IsOpen(fiefs[i])) open++;
        }

        if (post != null) return CountOtherCandidates(hero, clan, post) < open;
        for (int i = 0; i < fiefs.Count; i++)
        {
            if (IsOpen(fiefs[i]) && GovernorScore.IsUseful(hero, fiefs[i]) && CountOtherCandidates(hero, clan, fiefs[i]) < open)
                return true;
        }
        return false;
    }

    internal static bool IsOpen(Town town) => IsSafe(town) && !IsFilled(town);

    // Another free lord or hired wanderer of the clan would help this fief.
    internal static bool HasFreeCandidate(Clan clan, Town town) => CountOtherCandidates(null, clan, town) > 0;

    private static int CountOtherCandidates(Hero? except, Clan clan, Town town)
    {
        int count = 0;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (h != except && IsFreeCandidate(h, clan) && GovernorScore.IsUseful(h, town)) count++;
        }
        return count;
    }
}
