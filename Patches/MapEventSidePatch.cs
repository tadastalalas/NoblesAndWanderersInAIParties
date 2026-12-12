using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Battle records (auto-resolved battles) | gate: always | Postfix: every finishing simulated hit (killed or knocked out) counts one defeated enemy for the striker; internal method, string-named (same name and parameters in 1.4.7, 1.4.8, 1.5.7)
[HarmonyPatch(typeof(MapEventSide), "ApplySimulatedHitRewardToSelectedTroop")]
internal static class MapEventSidePatch
{
    private static void Postfix(CharacterObject strikerTroop, CharacterObject attackedTroop, bool isFinishingStrike)
    {
        if (isFinishingStrike) BattleRecordsBehavior.Instance?.RecordDefeat(strikerTroop, attackedTroop);
    }
}
