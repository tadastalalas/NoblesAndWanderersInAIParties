using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using WanderersInParties.Core;
using WanderersInParties.Data;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

internal class PartyManagementService
{
    internal bool AssignWandererToParty(Hero wanderer, Clan clan, MobileParty? hiringParty = null)
    {
        bool inPerson = hiringParty != null
                        && (wanderer.IsWanderer ? ModSettings.WanderersJoinInPerson : ModSettings.NoblesJoinInPerson);
        MobileParty? target = inPerson
            ? (CanJoinInPerson(wanderer, clan, hiringParty!) ? hiringParty : null)
            : SelectBestParty(wanderer, clan);
        if (target == null)
        {
            // Only dismiss an already-employed companion; a tavern wanderer mid-hire is left untouched.
            if (!inPerson && ModSettings.FireNoParty && wanderer.IsWanderer && wanderer.CompanionOf == clan && EligibilityChecker.CanTransferHero(wanderer))
                HeroCleanupUtility.CleanupHeroRoles(wanderer);
            return false;
        }

        if (wanderer.IsWanderer && wanderer.CompanionOf != clan)
            AddCompanionAction.Apply(clan, wanderer);

        wanderer.UpdateHomeSettlement();
        AddHeroToParty(wanderer, target);
        TryPromoteToPartyLeader(wanderer, target);
        return true;
    }

    // Runs from the daily clan tick: plain loops, no LINQ.
    private MobileParty? SelectBestParty(Hero hero, Clan clan)
    {
        List<MobileParty> eligible = [];
        foreach (MobileParty p in Campaign.Current.MobileParties)
        {
            if (IsEligibleParty(p, hero, clan)) eligible.Add(p);
        }

        if (eligible.Count == 0) return null;

        // Parties with room, fewest men first (stable: ties keep their order in eligible).
        List<MobileParty> available = [];
        for (int i = 0; i < eligible.Count; i++)
        {
            MobileParty p = eligible[i];
            if (p.Party.PartySizeLimit > p.MemberRoster.TotalManCount) available.Add(p);
        }
        SortByTotalManCountStable(available);

        PartyMode mode = hero.IsWanderer ? ModSettings.WhichParty : ModSettings.NoblesWhichParty;

        if (available.Count == 0) return eligible[MBRandom.RandomInt(eligible.Count)];
        if (available.Count == 1) return available[0];

        switch (mode)
        {
            case PartyMode.FewestTroops:
            {
                // First party with the fewest regulars.
                int best = 0;
                int bestValue = available[0].MemberRoster.TotalRegulars;
                for (int i = 1; i < available.Count; i++)
                {
                    int value = available[i].MemberRoster.TotalRegulars;
                    if (value < bestValue) { best = i; bestValue = value; }
                }
                return available[best];
            }
            case PartyMode.FewestHeroes:
            {
                // First party with the fewest heroes.
                int best = 0;
                int bestValue = available[0].MemberRoster.TotalHeroes;
                for (int i = 1; i < available.Count; i++)
                {
                    int value = available[i].MemberRoster.TotalHeroes;
                    if (value < bestValue) { best = i; bestValue = value; }
                }
                return available[best];
            }
            case PartyMode.ClanLeaderParty:
            {
                // First party led by the clan leader, else the first party.
                int best = 0;
                bool bestValue = available[0].LeaderHero.IsClanLeader;
                for (int i = 1; i < available.Count; i++)
                {
                    bool value = available[i].LeaderHero.IsClanLeader;
                    if (value && !bestValue) { best = i; bestValue = true; }
                }
                return available[best];
            }
            case PartyMode.BestRelation:
            {
                // First party whose leader has the best relation with the hero.
                int best = 0;
                int bestValue = available[0].LeaderHero.GetRelation(hero);
                for (int i = 1; i < available.Count; i++)
                {
                    int value = available[i].LeaderHero.GetRelation(hero);
                    if (value > bestValue) { best = i; bestValue = value; }
                }
                return available[best];
            }
            default:
                return available[MBRandom.RandomInt(available.Count)];
        }
    }

    // Insertion sort: stable, like the OrderBy it replaces.
    private static void SortByTotalManCountStable(List<MobileParty> parties)
    {
        for (int i = 1; i < parties.Count; i++)
        {
            MobileParty current = parties[i];
            int key = current.MemberRoster.TotalManCount;
            int j = i - 1;
            while (j >= 0 && parties[j].MemberRoster.TotalManCount > key)
            {
                parties[j + 1] = parties[j];
                j--;
            }
            parties[j + 1] = current;
        }
    }

    private bool IsEligibleParty(MobileParty p, Hero hero, Clan clan) =>
        p.IsActive && p.IsLordParty && p.LeaderHero?.Clan == clan
        && p.MapEvent == null && p.SiegeEvent == null && !p.IsDisbanding
        && (hero.IsWanderer || ModSettings.NoblesMaxPerParty <= 0 || CountNonLeaderNobles(p) < ModSettings.NoblesMaxPerParty);

    private bool CanJoinInPerson(Hero hero, Clan clan, MobileParty party) =>
        IsEligibleParty(party, hero, clan) && party.Party.PartySizeLimit > party.MemberRoster.TotalManCount;

    internal static int CountNonLeaderNobles(MobileParty party)
    {
        int count = 0;
        TroopRoster roster = party.MemberRoster;
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject c = roster.GetCharacterAtIndex(i);
            if (c.IsHero && c.Occupation == Occupation.Lord && c.HeroObject != party.LeaderHero) count++;
        }
        return count;
    }

    private void AddHeroToParty(Hero wanderer, MobileParty party)
    {
        if (party.MemberRoster.Contains(wanderer.CharacterObject))
            return;

        AddHeroToPartyAction.Apply(wanderer, party, showNotification: false);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} joined the: {party.Name}.");
    }

    private void TryPromoteToPartyLeader(Hero candidate, MobileParty party)
    {
        Hero current = party.LeaderHero;
        if (ModSettings.NoblesPartySwap == SwapMode.Never || !candidate.IsLord || candidate.IsNoncombatant
            || current == null || current.IsClanLeader) return;
        if (!ShouldBecomeLeader(candidate, current)) return;

        string oldPartyName = party.Name.ToString();
        party.ChangePartyLeader(candidate);
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{candidate.Name} became new leader of: {oldPartyName}.");
    }

    // CommandThenAge = command score, age breaks ties. AgeThenCommand = age, command score breaks ties.
    private static bool ShouldBecomeLeader(Hero candidate, Hero current) =>
        ModSettings.NoblesPartySwap == SwapMode.CommandThenAge ? HasBetterCommandScore(candidate, current) : IsOlderOrBetterCommander(candidate, current);

    private static bool HasBetterCommandScore(Hero candidate, Hero current)
    {
        float c = VanillaScores.HeroPartyCommandScore(candidate);
        float l = VanillaScores.HeroPartyCommandScore(current);
        return c > l || (c == l && candidate.Age > current.Age);
    }

    private static bool IsOlderOrBetterCommander(Hero candidate, Hero current) =>
        candidate.Age > current.Age
        || (candidate.Age == current.Age
            && VanillaScores.HeroPartyCommandScore(candidate) > VanillaScores.HeroPartyCommandScore(current));
}
