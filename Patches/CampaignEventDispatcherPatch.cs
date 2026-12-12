using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Party integrity diagnostics | gate: always (log file only) | Finalizer: when a party's AI hourly tick throws, the party, its leader and roster and the exception go to the mod log; void, so Harmony rethrows the original exception with its stack trace and nothing else changes
[HarmonyPatch(typeof(CampaignEventDispatcher), nameof(CampaignEventDispatcher.AiHourlyTick))]
internal static class CampaignEventDispatcherPatch
{
    private static void Finalizer(MobileParty party, Exception __exception)
    {
        if (__exception != null) PartyIntegrity.ReportAiTickException(party, __exception);
    }
}
