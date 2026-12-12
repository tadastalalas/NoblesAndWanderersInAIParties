using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Battle records (battles fought in person) | gate: campaign battle missions of a map event (no arena, tournament or practice) | Postfix: an enemy killed or knocked out counts one defeated enemy for the striker (the rider when the striker is a mount); internal method, string-named (same name and parameters in 1.4.7, 1.4.8, 1.5.7)
[HarmonyPatch(typeof(Mission), "OnAgentRemoved")]
internal static class MissionPatch
{
    private static void Postfix(Mission __instance, Agent affectedAgent, Agent affectorAgent, AgentState agentState)
    {
        if (agentState != AgentState.Killed && agentState != AgentState.Unconscious) return;
        if (affectedAgent == null || affectorAgent == null || !affectedAgent.IsHuman) return;
        if (Campaign.Current == null || MapEvent.PlayerMapEvent == null || __instance == null
            || __instance.CombatType != Mission.MissionCombatType.Combat) return;

        Agent striker = affectorAgent.IsMount ? affectorAgent.RiderAgent : affectorAgent;
        if (striker == null || striker == affectedAgent || !striker.IsEnemyOf(affectedAgent)) return;

        BattleRecordsBehavior.Instance?.RecordDefeat(striker.Character as CharacterObject, affectedAgent.Character as CharacterObject);
    }
}
