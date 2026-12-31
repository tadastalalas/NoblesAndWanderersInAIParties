using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace WanderersInParties.Behaviors;

// Who may found his own clan through vanilla's "I wish to reward you for your services" and who goes with him. Dialog paths only.
internal static class NobleClanRules
{
    // A lord of the player's clan outside the player's family (companions: vanilla already offers it). Active excludes
    // prisoners, fugitives and the disabled. He must be free to leave: in the main party, leading his own party or in none,
    // never a member of another party (vanilla would hand that whole party to the new clan).
    internal static bool CanFoundClan(Hero? hero) =>
        hero != null && hero != Hero.MainHero && hero.IsAlive && !hero.IsChild
        && hero.HeroState == Hero.CharacterStates.Active
        && hero.CompanionOf == null && hero.Clan == Clan.PlayerClan && hero.Occupation == Occupation.Lord
        && IsFreeToLeave(hero) && !IsPlayerFamily(hero, GetLineage(Hero.MainHero));

    // The founder's spouse and descendants with their spouses who are lords of the player's clan and not the player's family.
    // A spouse may also be a companion of the player.
    internal static List<Hero> GetHousehold(Hero founder)
    {
        HashSet<Hero> playerLine = GetLineage(Hero.MainHero);
        List<Hero> result = [];
        HashSet<Hero> seen = [founder];
        List<Hero> open = [founder];
        for (int i = 0; i < open.Count; i++)
        {
            Hero h = open[i];
            if (h.Spouse != null && seen.Add(h.Spouse)
                && (IsMovable(h.Spouse, playerLine) || IsMovableCompanion(h.Spouse, playerLine))) result.Add(h.Spouse);
            foreach (Hero child in h.Children)
            {
                if (!seen.Add(child)) continue;
                open.Add(child);
                if (IsMovable(child, playerLine)) result.Add(child);
            }
        }
        return result;
    }

    private static bool IsFreeToLeave(Hero hero)
    {
        MobileParty? party = hero.PartyBelongedTo;
        return party == null || party == MobileParty.MainParty || party.LeaderHero == hero;
    }

    private static bool IsMovable(Hero hero, HashSet<Hero> playerLine) =>
        hero.IsAlive && hero.Clan == Clan.PlayerClan && hero.CompanionOf == null && !IsPlayerFamily(hero, playerLine);

    // Not while the player still counts on him: solving an issue, on the way to a post or in a battle.
    private static bool IsMovableCompanion(Hero hero, HashSet<Hero> playerLine) =>
        hero.IsAlive && hero.IsWanderer && hero.IsPlayerCompanion && !IsPlayerFamily(hero, playerLine)
        && !hero.IsTraveling && !HeroCleanupUtility.IsSolvingIssue(hero) && EligibilityChecker.CanTransferHero(hero);

    // Blood relatives of the player (a shared ancestor; ancestors and descendants included; Make Family sets parents too)
    // and their spouses, the player's own spouse included.
    private static bool IsPlayerFamily(Hero hero, HashSet<Hero> playerLine) =>
        GetLineage(hero).Overlaps(playerLine) || (hero.Spouse != null && GetLineage(hero.Spouse).Overlaps(playerLine));

    // The hero and all his known ancestors. Make Family can set any parents, so cycles are possible.
    private static HashSet<Hero> GetLineage(Hero hero)
    {
        HashSet<Hero> result = [hero];
        List<Hero> open = [hero];
        for (int i = 0; i < open.Count; i++)
        {
            Hero h = open[i];
            if (h.Father != null && result.Add(h.Father)) open.Add(h.Father);
            if (h.Mother != null && result.Add(h.Mother)) open.Add(h.Mother);
        }
        return result;
    }
}
