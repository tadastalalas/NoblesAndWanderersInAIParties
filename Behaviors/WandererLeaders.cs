using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Library;
using WanderersInParties.Compat;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI clans may give a party to a hired wanderer when no lord of the clan can take it | gate: setting:WandererPartyLeaders, managed AI clan
// Only for choosing a leader: never used to take the command from a wanderer who already leads.
internal static class WandererLeaders
{
    internal static bool CanBeChosenAsLeader(Hero hero) =>
        ModSettings.WandererPartyLeaders
        && ClanRules.IsHiredAiWanderer(hero) && ClanRules.IsManaged(hero.CompanionOf)
        && IsAbleToLead(hero)
        && !GovernorRules.IsNeededInFief(hero)
        && BellumCompat.CanLead(hero);

    // The same for a wanderer of any clan, the player's companions included.
    private static bool IsAbleToLead(Hero hero) =>
        hero.IsActive && IsFit(hero) && !hero.IsChild && !hero.IsPregnant && !hero.IsNoncombatant
        && hero.GovernorOf == null && hero.CanLeadParty()
        && !EligibilityChecker.IsHeld(hero)
        && WanderersInPartiesBehavior.Instance?.IsLeaving(hero) != true;

    // Who takes over from a leader who died or left: the best lord of the clan in the party, else the best wanderer in it. In the
    // player's clan a companion may take over a caravan too; hired wanderers of AI clans lead only lord parties.
    internal static Hero? FindSuccessorInParty(MobileParty party, Hero? except)
    {
        Hero? bestLord = null, bestWanderer = null;
        float lordScore = 0f, wandererScore = 0f;
        TroopRoster roster = party.MemberRoster;
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject character = roster.GetCharacterAtIndex(i);
            Hero? hero = character.IsHero ? character.HeroObject : null;
            if (hero == null || hero == except || hero.Clan != party.ActualClan || !IsFit(hero) || hero.IsChild) continue;

            if (!hero.IsWanderer) KeepBetter(hero, ref bestLord, ref lordScore);
            else if (hero.IsPlayerCompanion ? IsAbleToLead(hero) : party.IsLordParty && CanBeChosenAsLeader(hero))
                KeepBetter(hero, ref bestWanderer, ref wandererScore);
        }
        return bestLord ?? bestWanderer;
    }

    // Replaces CharacterObject.IsHero in KillCharacterAction.MakeDead's search for the hero who takes over a dead leader's party
    // (all clans, the dead leader is still in the roster). Without a successor of the clan any other hero but a hired wanderer may, as in vanilla.
    internal static bool IsChosenSuccessor(CharacterObject character)
    {
        Hero? hero = character.IsHero ? character.HeroObject : null;
        if (hero == null) return false;

        MobileParty? party = hero.PartyBelongedTo;
        bool isWanderer = ClanRules.IsHiredAiWanderer(hero);
        if (party == null || !ClanRules.IsManaged(party.ActualClan)) return !isWanderer;

        Hero? successor = FindSuccessorInParty(party, null);
        if (successor == null) return !isWanderer;
        return successor == hero && (!isWanderer || BellumCompat.TrySupport(hero));
    }

    // The best free wanderer for a new party. Only a proposal: the game still decides whether the clan gets one.
    internal static Hero? FindFreeWanderer(Clan clan)
    {
        Hero? best = null;
        float bestScore = 0f;
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero hero = companions[i];
            if (IsFree(hero) && CanBeChosenAsLeader(hero)) KeepBetter(hero, ref best, ref bestScore);
        }
        return best;
    }

    // The best free wanderer to send to an existing party. The caller must send him: Bellum Civile may just have signed him.
    internal static Hero? TakeFreeWanderer(Clan clan, bool inSettlement)
    {
        List<Hero> candidates = [];
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero hero = companions[i];
            if (IsFree(hero) && (!inSettlement || hero.CurrentSettlement != null) && CanBeChosenAsLeader(hero)) candidates.Add(hero);
        }
        candidates.Sort(VanillaScores.ByCommandScoreDesc);

        for (int i = 0; i < candidates.Count; i++)
        {
            if (BellumCompat.TrySupport(candidates[i])) return candidates[i];
        }
        return null;
    }

    private static bool IsFree(Hero hero) => hero.PartyBelongedTo == null && hero.PartyBelongedToAsPrisoner == null;

    private static bool IsFit(Hero hero) => hero.IsAlive && hero.DeathMark == KillCharacterAction.KillCharacterActionDetail.None;

    private static void KeepBetter(Hero hero, ref Hero? best, ref float bestScore)
    {
        float score = VanillaScores.HeroPartyCommandScore(hero);
        if (best != null && score <= bestScore) return;
        best = hero;
        bestScore = score;
    }
}
