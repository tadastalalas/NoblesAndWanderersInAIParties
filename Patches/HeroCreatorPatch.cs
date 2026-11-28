using HarmonyLib;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Wanderer development (age range, stronger best skills, auto attributes) | gate: setting:EnableWandererDevelopment | Postfix: adjusts every new wanderer right after vanilla creates it
// WIP-FEATURE: Dress new wanderers | gate: setting:DressNewWanderers | Postfix: troop kit after development, so it fits the final skills
[HarmonyPatch(typeof(HeroCreator), nameof(HeroCreator.CreateSpecialHero))]
internal static class HeroCreatorPatch
{
    private static void Postfix(CharacterObject template, Clan? faction, Hero __result)
    {
        if (template == null || __result?.HeroDeveloper == null || template.Occupation != Occupation.Wanderer) return;
        if (ModSettings.EnableWandererDevelopment)
            WandererDeveloper.Apply(__result);
        if (ModSettings.DressNewWanderers && WandererDresser.ShouldDress(template, __result, faction))
            WandererDresser.Dress(__result);
    }
}
