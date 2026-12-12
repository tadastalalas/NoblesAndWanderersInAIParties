using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Wanderers serving an AI clan can be taken prisoner | gate: always | Postfix: vanilla only allows lords, player companions and special heroes, so AI clan companions were always made fugitives by MapEvent.CaptureDefeatedPartyMembers
[HarmonyPatch(typeof(Hero), nameof(Hero.CanBecomePrisoner))]
internal static class HeroCanBecomePrisonerPatch
{
    private static void Postfix(Hero __instance, ref bool __result)
    {
        if (!__result && __instance != Hero.MainHero
                      && __instance.IsWanderer && __instance.CompanionOf != null)
        {
            __result = true;
        }
    }
}

// WIP-FEATURE: Promotion line in a raised wanderer's encyclopedia text | gate: the hero has a promotion record | Postfix (low priority, after Bellum Civile's): appends one sentence of recorded data to the lord text the game builds; Hero.EncyclopediaText is never set, so other mods' descriptions stay
[HarmonyPatch(typeof(Hero), nameof(Hero.SetHeroEncyclopediaTextAndLinks))]
[HarmonyPriority(Priority.Low)]
internal static class HeroSetHeroEncyclopediaTextAndLinksPatch
{
    private static void Postfix(Hero o, ref TextObject __result)
    {
        if (o == null || __result == null) return;
        TextObject? record = ServiceRecordsBehavior.Instance?.GetPromotionText(o);
        if (record != null) __result = Texts.EncyclopediaTextWithRecord(__result, record);
    }
}

// WIP-FEATURE: Party integrity diagnostics | gate: always (log file only) | Postfix: CompanionOf has no campaign event; a companion leading a party who loses it without another clan is a clanless leader (vanilla's wage calculation crashes), so who did it is logged with a stack trace
[HarmonyPatch(typeof(Hero), nameof(Hero.CompanionOf), MethodType.Setter)]
internal static class HeroCompanionOfSetterPatch
{
    private static void Postfix(Hero __instance) => PartyIntegrity.CheckClanlessLeader(__instance, "Hero.CompanionOf was set");
}
