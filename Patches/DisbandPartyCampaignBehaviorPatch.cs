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

// WIP-FEATURE: Wanderers hired by AI clans never lead parties | gate: always | Prefix: when an AI party loses its leader, vanilla sends the first free clan hero in a settlement to lead it, and Clan.Heroes also holds the clan's hired wanderers (vanilla AI clans have none). Only when that first hero is such a wanderer the same choice is made without them; nobody left: the party waits to disband, as vanilla does then. Otherwise vanilla runs unchanged.
[HarmonyPatch(typeof(DisbandPartyCampaignBehavior), "OnPartyDisbandStarted")]
internal static class DisbandPartyCampaignBehaviorOnPartyDisbandStartedPatch
{
    private static bool Prefix(MobileParty party, Dictionary<MobileParty, CampaignTime> ____partiesThatWaitingToDisband)
    {
        Clan? clan = party?.ActualClan;
        if (party == null || clan == null || clan == Clan.PlayerClan || ____partiesThatWaitingToDisband == null
            || party.MemberRoster.Count < Balance.PartyLeaders.DisbandPartySizeLimitForAiParties)
            return true;

        Hero? vanillaChoice = FindLeader(clan, skipHiredWanderers: false);
        if (!ClanRules.IsHiredAiWanderer(vanillaChoice)) return true;

        Hero? leader = FindLeader(clan, skipHiredWanderers: true);
        if (leader != null)
            TeleportHeroAction.ApplyDelayedTeleportToPartyAsPartyLeader(leader, party);
        else
            ____partiesThatWaitingToDisband.Add(party, CampaignTime.DaysFromNow(Balance.PartyLeaders.DisbandDelayDays));

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"{party.StringId} lost its leader: vanilla would send {vanillaChoice!.Name} (hired wanderer); {(leader != null ? leader.Name + " goes instead" : "no other hero, the party waits to disband")}.");
        return false;
    }

    // Vanilla's choice (1.4.8 and 1.5.7): the first hero in Clan.Heroes order who passes this filter.
    private static Hero? FindLeader(Clan clan, bool skipHiredWanderers)
    {
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero hero = heroes[i];
            if (hero.PartyBelongedTo == null && hero.IsActive && hero.DeathMark == KillCharacterAction.KillCharacterActionDetail.None
                && hero.CurrentSettlement != null && hero.GovernorOf == null
                && (!hero.CurrentSettlement.IsUnderSiege || !hero.CurrentSettlement.IsUnderRaid)
                && !(skipHiredWanderers && ClanRules.IsHiredAiWanderer(hero)))
                return hero;
        }
        return null;
    }
}
