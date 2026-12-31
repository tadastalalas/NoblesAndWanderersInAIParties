using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Free or capture defeated AI clan lords and wanderers you already know | gate: always | Postfix: vanilla's liberate-known-hero condition widened to lords and wanderers
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_liberate_known_hero_on_condition")]
internal static class LordConversationsCampaignBehaviorConversationLiberateKnownHeroOnConditionPatch
{
    private static void Postfix(ref bool __result)
    {
        if (!__result)
        {
            Hero? hero = Hero.OneToOneConversationHero;
            if (hero != null
                && Campaign.Current.CurrentConversationContext == ConversationContext.FreeOrCapturePrisonerHero
                && !Campaign.Current.ConversationManager.CurrentConversationIsFirst
                && hero.HasMet
                && (hero.Occupation == Occupation.Lord || hero.Occupation == Occupation.Wanderer))
            {
                __result = true;
            }
        }
    }
}

// WIP-FEATURE: Free or capture defeated AI clan lords and wanderers you never met | gate: always | Postfix: vanilla's liberate-unmet-hero condition widened to lords and wanderers
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_liberate_unmet_hero_on_condition")]
internal static class LordConversationsCampaignBehaviorConversationLiberateUnmetHeroOnConditionPatch
{
    private static void Postfix(ref bool __result)
    {
        if (!__result)
        {
            Hero? hero = Hero.OneToOneConversationHero;
            if (hero != null
                && Campaign.Current.CurrentConversationContext == ConversationContext.FreeOrCapturePrisonerHero
                && !Campaign.Current.ConversationManager.CurrentConversationIsFirst
                && !hero.HasMet
                && (hero.Occupation == Occupation.Lord || hero.Occupation == Occupation.Wanderer))
            {
                __result = true;
            }
        }
    }
}

// WIP-FEATURE: Wanderers serving an AI clan cannot be hired by the player, nor one who left a clan this very moment (other mods don't know it yet; the same for AI lords, see Households.CanBeHired) | gate: always | Postfix: vanilla's hire condition turned off for both
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_hero_hire_on_condition")]
internal static class LordConversationsCampaignBehaviorConversationHeroHireOnConditionPatch
{
    private static void Postfix(ref bool __result)
    {
        if (__result)
        {
            Hero? hero = Hero.OneToOneConversationHero;
            if (hero != null
                && !hero.IsPlayerCompanion
                && (hero.Clan != null || ServiceNotices.IsLeaveUntold(hero)))
            {
                __result = false;
            }
        }
    }
}
