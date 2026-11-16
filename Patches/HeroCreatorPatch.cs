using HarmonyLib;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Wanderer development (age range, stronger best skills, auto attributes) | gate: setting:EnableWandererDevelopment | Postfix: adjusts every new wanderer right after vanilla creates it
[HarmonyPatch(typeof(HeroCreator), nameof(HeroCreator.CreateSpecialHero))]
internal static class HeroCreatorPatch
{
    private static void Postfix(CharacterObject template, Hero __result)
    {
        if (!ModSettings.EnableWandererDevelopment) return;
        if (template == null || __result?.HeroDeveloper == null || template.Occupation != Occupation.Wanderer) return;
        WandererDeveloper.Apply(__result);
    }
}
