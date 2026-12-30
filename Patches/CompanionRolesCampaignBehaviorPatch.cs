using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using WanderersInParties.Behaviors;
using WanderersInParties.Compat;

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

// WIP-FEATURE: A companion the player dismisses keeps his gear, goes home and can be hired again, like a wanderer who leaves an AI clan | gate: a wanderer; not while another mod replaces the method | Prefix: vanilla fires him and then deletes him from the world (KillCharacterAction.ApplyByRemove)
[HarmonyPatch(typeof(CompanionRolesCampaignBehavior), "companion_fire_on_consequence")]
internal static class CompanionRolesCampaignBehaviorCompanionFireOnConsequencePatch
{
    private static bool Prefix(MethodBase __originalMethod)
    {
        Hero? hero = Hero.OneToOneConversationHero;
        ContractService? contracts = WanderersInPartiesBehavior.Instance?.Contracts;
        if (hero == null || contracts == null || !hero.IsWanderer || !hero.IsPlayerCompanion || OtherPatches.Replace(__originalMethod)) return true;

        contracts.Depart(hero, LeaveReasons.Dismissed);
        if (PlayerEncounter.Current != null) PlayerEncounter.LeaveEncounter = true;
        return false;
    }
}

// WIP-FEATURE: A companion who dislikes the player (relation below -10) leaves in anger instead of being deleted from the world, see WanderersInPartiesBehavior.OnHeroRelationChanged | gate: a wanderer; not while another mod changes the method | Prefix: vanilla calls KillCharacterAction.ApplyByRemove here, and only for the player's companions
[HarmonyPatch(typeof(CompanionRolesCampaignBehavior), "OnHeroRelationChanged")]
internal static class CompanionRolesCampaignBehaviorOnHeroRelationChangedPatch
{
    internal static readonly MethodBase? Target = AccessTools.Method(typeof(CompanionRolesCampaignBehavior), "OnHeroRelationChanged");

    private static bool Prefix(Hero effectiveHero, Hero effectiveHeroGainedRelationWith, int relationChange)
    {
        if (relationChange >= 0 || effectiveHero == null || effectiveHeroGainedRelationWith == null) return true;
        bool ours = (effectiveHero.IsPlayerCompanion && effectiveHero.IsWanderer)
                    || (effectiveHeroGainedRelationWith.IsPlayerCompanion && effectiveHeroGainedRelationWith.IsWanderer);
        return !ours || OtherPatches.Replace(Target);
    }
}
