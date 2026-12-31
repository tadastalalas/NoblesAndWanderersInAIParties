using HarmonyLib;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using WanderersInParties.UI;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Couples stand side by side in the town menu | gate: always (no couple, vanilla's order) | Postfix: vanilla has just sorted the portraits, no event tells about it
[HarmonyPatch(typeof(SettlementMenuOverlayVM), "UpdateCharacterList")]
internal static class SettlementMenuOverlayVMPatch
{
    private static void Postfix(SettlementMenuOverlayVM __instance)
    {
        if (__instance?.CharacterList == null) return;
        CoupleMarks.PlaceSideBySide(__instance.CharacterList);
    }
}
