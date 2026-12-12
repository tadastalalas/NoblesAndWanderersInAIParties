using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Encyclopedia;
using TaleWorlds.CampaignSystem.Encyclopedia.Pages;
using WanderersInParties.Core;
using WanderersInParties.UI;

namespace WanderersInParties.Patches;

// WIP-FEATURE: "Defeated" sort on the encyclopedia hero list | gate: always | Postfix: adds a sort controller to the list vanilla builds
[HarmonyPatch(typeof(DefaultEncyclopediaHeroPage), "InitializeSortControllers")]
internal static class DefaultEncyclopediaHeroPagePatch
{
    private static void Postfix(ref IEnumerable<EncyclopediaSortController> __result)
    {
        List<EncyclopediaSortController> list = __result as List<EncyclopediaSortController> ?? (__result != null ? new List<EncyclopediaSortController>(__result) : []);
        list.Add(new EncyclopediaSortController(Texts.SortDefeated, new DefeatedHeroComparer()));
        __result = list;
    }
}
