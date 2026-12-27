using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Behaviors;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Heroes of a disbanded party go to a settlement instead of the garrison | gate: always | Prefix: vanilla MergeDisbandPartyToFortification adds the whole roster (heroes included) to the garrison, so heroes must leave the roster before it runs
[HarmonyPatch(typeof(DisbandPartyCampaignBehavior), "OnPartyDisbanded")]
internal static class DisbandPartyCampaignBehaviorOnPartyDisbandedPatch
{
    private static void Prefix(MobileParty disbandParty, Settlement relatedSettlement)
    {
        TroopRoster? roster = disbandParty?.MemberRoster;
        if (roster == null) return;

        for (int i = roster.Count - 1; i >= 0; i--)
        {
            CharacterObject character = roster.GetCharacterAtIndex(i);
            if (character == null || !character.IsHero || character.IsPlayerCharacter) continue;

            Hero hero = character.HeroObject;
            roster.AddToCounts(character, -roster.GetElementNumber(i));

            if (!hero.IsAlive) continue;
            Settlement? target = relatedSettlement ?? hero.HomeSettlement ?? hero.BornSettlement;
            if (target != null)
                EnterSettlementAction.ApplyForCharacterOnly(hero, target);
        }
    }
}

// WIP-FEATURE: An AI party without a leader gets a free lord of the clan, else its best free hired wanderer; nobody an empty fief needs | gate: always for lords, setting:WandererPartyLeaders for wanderers, setting:AiGovernors for the fiefs | Prefix: vanilla sends the first free clan hero in a settlement, and Clan.Heroes also holds the clan's hired wanderers (vanilla AI clans have none). Only when that first hero is such a wanderer or needed in a fief the choice is made here; nobody: the party waits to disband, as vanilla does then. Otherwise vanilla runs unchanged, also for a party Bellum Civile retires.
[HarmonyPatch(typeof(DisbandPartyCampaignBehavior), "OnPartyDisbandStarted")]
internal static class DisbandPartyCampaignBehaviorOnPartyDisbandStartedPatch
{
    private static bool Prefix(MobileParty party, Dictionary<MobileParty, CampaignTime> ____partiesThatWaitingToDisband)
    {
        Clan? clan = party?.ActualClan;
        if (party == null || clan == null || clan == Clan.PlayerClan || ____partiesThatWaitingToDisband == null
            || party.MemberRoster.Count < Balance.PartyLeaders.DisbandPartySizeLimitForAiParties)
            return true;
        if (BellumCompat.IsRetiring(party)) return true;

        Hero? vanillaChoice = FindLeader(clan, onlyFreeLords: false);
        if (vanillaChoice == null || IsFreeLord(vanillaChoice)) return true;

        Hero? leader = FindLeader(clan, onlyFreeLords: true)
                       ?? (party.IsLordParty ? WandererLeaders.TakeFreeWanderer(clan, inSettlement: true) : null);
        if (leader != null)
            TeleportHeroAction.ApplyDelayedTeleportToPartyAsPartyLeader(leader, party);
        else
            ____partiesThatWaitingToDisband.Add(party, CampaignTime.DaysFromNow(Balance.PartyLeaders.DisbandDelayDays));

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"{party.StringId} lost its leader: vanilla would send {vanillaChoice.Name} ({(vanillaChoice.IsLord ? "needed in a fief" : "hired wanderer")}); {(leader != null ? leader.Name + (leader.IsLord ? " (lord)" : " (hired wanderer)") + " goes" : "nobody goes, the party waits to disband")}.");
        return false;
    }

    private static bool IsFreeLord(Hero hero) => !ClanRules.IsHiredAiWanderer(hero) && !GovernorRules.IsNeededInFief(hero);

    // Vanilla's choice (1.4.8 and 1.5.7): the first hero in Clan.Heroes order who passes this filter.
    private static Hero? FindLeader(Clan clan, bool onlyFreeLords)
    {
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero hero = heroes[i];
            if (hero.PartyBelongedTo == null && hero.IsActive && hero.DeathMark == KillCharacterAction.KillCharacterActionDetail.None
                && hero.CurrentSettlement != null && hero.GovernorOf == null
                && (!hero.CurrentSettlement.IsUnderSiege || !hero.CurrentSettlement.IsUnderRaid)
                && (!onlyFreeLords || IsFreeLord(hero)))
                return hero;
        }
        return null;
    }
}
