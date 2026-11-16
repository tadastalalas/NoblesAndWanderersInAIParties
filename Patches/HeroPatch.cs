using HarmonyLib;
using TaleWorlds.CampaignSystem;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Wanderers serving an AI clan can be taken prisoner | gate: always | Postfix: vanilla only allows lords, player companions and special heroes, so AI clan companions were always made fugitives by MapEvent.CaptureDefeatedPartyMembers
[HarmonyPatch(typeof(Hero), nameof(Hero.CanBecomePrisoner))]
internal static class HeroPatch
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
