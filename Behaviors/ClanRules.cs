using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace WanderersInParties.Behaviors;

// Which clans the mod manages and their hired wanderers. Daily paths: plain loops, no LINQ.
internal static class ClanRules
{
    // AI clans the mod manages: not the player's, not bandits, not eliminated, not minor factions (Bellum Civile mercenary companies included).
    internal static bool IsManaged(Clan? clan) => IsAi(clan) && !clan!.IsMinorFaction;

    internal static bool IsAi(Clan? clan) =>
        clan != null && clan != Clan.PlayerClan && !clan.IsBanditFaction && !clan.IsEliminated;

    // Living wanderers hired by the clan, prisoners included (the companion limit counts them too). A wanderer who already
    // left and only waits to be sent home (a prisoner until he is free) no longer counts.
    internal static int CountWanderers(Clan clan)
    {
        int count = 0;
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (h.IsAlive && h.IsWanderer && !IsLeaving(h)) count++;
        }
        return count;
    }

    // Snapshot: callers may fire or promote while iterating. includeLeaving: also those who already left (clan destruction).
    internal static List<Hero> GetWanderers(Clan clan, bool includeLeaving = false)
    {
        List<Hero> result = [];
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (h.IsAlive && h.IsWanderer && (includeLeaving || !IsLeaving(h))) result.Add(h);
        }
        return result;
    }

    private static bool IsLeaving(Hero hero) => WanderersInPartiesBehavior.Instance?.IsLeaving(hero) == true;

    // A wanderer hired by an AI clan (the player's companions and raised wanderers, who are lords, are not). He never leads a party:
    // his contract ends, and vanilla's party-leader code expects every hero of an AI clan to be a lord.
    internal static bool IsHiredAiWanderer(Hero? hero) =>
        hero != null && hero.IsWanderer && hero.CompanionOf != null && hero.CompanionOf != Clan.PlayerClan;

    // Replaces CharacterObject.IsHero in KillCharacterAction.MakeDead's search for the hero who takes over a dead leader's party.
    internal static bool CanTakeOverParty(CharacterObject character) =>
        character.IsHero && !IsHiredAiWanderer(character.HeroObject);

    // Snapshot of Clan.All, so clans may change while the caller works.
    internal static List<Clan> SnapshotClans() => new(Clan.All);
}
