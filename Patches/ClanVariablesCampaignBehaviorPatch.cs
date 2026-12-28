using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Patches;

// WIP-FEATURE: AI clans appoint proper governors | gate: setting:AiGovernors, managed AI clan, campaign started (vanilla also calls this while a new game is created) | Prefix: vanilla only looks at free lords and would replace our choice, wanderers first, every day
[HarmonyPatch(typeof(ClanVariablesCampaignBehavior), "UpdateGovernorsOfClan")]
internal static class ClanVariablesCampaignBehaviorPatch
{
    // High: another mod's prefix that chooses governors itself is skipped once this one has chosen, whatever the load order.
    [HarmonyPriority(Priority.High)]
    private static bool Prefix(Clan clan) => WanderersInPartiesBehavior.Instance?.Governors?.TryUpdate(clan) != true;
}
