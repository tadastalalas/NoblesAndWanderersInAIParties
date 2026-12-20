using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Lords of the player's clan who are not the player's family can found their own clan | gate: NobleClanRules.CanFoundClan | Postfix: vanilla offers "I wish to reward you for your services" only to companions; raised wanderers and other lords lost it. Same kingdom leader and at-sea rules as vanilla
[HarmonyPatch(typeof(CompanionRolesCampaignBehavior), "turn_companion_to_lord_on_condition")]
internal static class CompanionRolesCampaignBehaviorTurnCompanionToLordOnConditionPatch
{
    private static void Postfix(ref bool __result, ref bool ____playerConfirmedTheAction)
    {
        if (__result || Hero.MainHero?.IsKingdomLeader != true) return;
        Hero? hero = Hero.OneToOneConversationHero;
        if (!NobleClanRules.CanFoundClan(hero) || hero!.PartyBelongedTo?.IsCurrentlyAtSea == true) return;

        // Vanilla resets it whenever the option is shown; its thank-you line reads it.
        ____playerConfirmedTheAction = false;
        __result = true;
    }
}

// WIP-FEATURE: Lords of the player's clan who are not the player's family can found their own clan | gate: NobleClanRules.CanFoundClan | Postfix: vanilla's "relieve me of my caravan duties first" reply checks companions only; a lord leading a caravan gets it too instead of taking the caravan to his new clan
[HarmonyPatch(typeof(CompanionRolesCampaignBehavior), "companion_is_leading_caravan_condition")]
internal static class CompanionRolesCampaignBehaviorCompanionIsLeadingCaravanConditionPatch
{
    private static void Postfix(ref bool __result)
    {
        if (__result) return;
        Hero? hero = Hero.OneToOneConversationHero;
        if (NobleClanRules.CanFoundClan(hero) && hero!.PartyBelongedTo?.IsCaravan == true) __result = true;
    }
}
