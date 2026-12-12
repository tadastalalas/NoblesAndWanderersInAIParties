using System;
using System.Diagnostics;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: No crash when a landless rebel clan with hired wanderers is wiped out | gate: always | Finalizer: vanilla DailyTickClan walks clan.Heroes backwards killing every hero; killing the leader destroys the clan, ContractService.OnClanDestroyed takes the hired wanderers out of it, the list shrinks and the next read is out of range. Every hero still in the clan is dead by then (DestroyClanAction removed them, the leader before it), so the rest of the loop would do nothing: only that exception is dropped.
[HarmonyPatch(typeof(RebellionsCampaignBehavior), "DailyTickClan")]
internal static class RebellionsCampaignBehaviorPatch
{
    private static Exception? Finalizer(Exception? __exception, Clan clan)
    {
        if (__exception is not ArgumentOutOfRangeException || clan == null || !clan.IsEliminated
            || !ThrownByOwnListRead(__exception))
            return __exception;

        WipLog.Warn($"{clan.Name} was destroyed during the rebel clan cleanup and its hero list shrank; the rest of the cleanup was skipped (every hero left was already dead).");
        return null;
    }

    // The first frame outside the framework and TaleWorlds.Library (MBReadOnlyList) must be DailyTickClan itself
    // (DailyTickClan_PatchN once patched): an exception thrown inside a kill or by another mod is never dropped.
    private static bool ThrownByOwnListRead(Exception exception)
    {
        StackFrame[]? frames = new StackTrace(exception, false).GetFrames();
        if (frames == null) return false;
        for (int i = 0; i < frames.Length; i++)
        {
            MethodBase? method = frames[i].GetMethod();
            string? ns = method?.DeclaringType?.Namespace;
            if (ns != null && (ns.StartsWith("System", StringComparison.Ordinal) || ns == "TaleWorlds.Library"))
                continue;
            return method != null && method.Name.StartsWith("DailyTickClan", StringComparison.Ordinal);
        }
        return false;
    }
}
