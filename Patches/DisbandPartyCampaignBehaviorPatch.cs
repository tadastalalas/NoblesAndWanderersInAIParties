using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Heroes of a disbanded party go to a settlement instead of the garrison | gate: always | Prefix: vanilla MergeDisbandPartyToFortification adds the whole roster (heroes included) to the garrison, so heroes must leave the roster before it runs
[HarmonyPatch(typeof(DisbandPartyCampaignBehavior), "OnPartyDisbanded")]
internal static class DisbandPartyCampaignBehaviorPatch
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
