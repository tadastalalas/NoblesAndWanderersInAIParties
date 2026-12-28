using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Compat;

// WIP-FEATURE: Harvest And Production does not choose governors while this mod does | gate: Harvest And Production patches vanilla's governor choice, setting:AiGovernors | Prefix: on its own patch method, so it does nothing and vanilla or this mod chooses, whichever mod is loaded first; setting off = its choice works again
internal static class HarvestAndProductionCompat
{
    // Its module id, assembly name and Harmony id.
    internal const string ModName = "HarvestAndProduction";
    private const string TargetMethodName = "UpdateGovernorsOfClan";

    // Its governor choice could not be turned off, and the player has not been told yet since the game was started.
    internal static bool IsWarningPending { get; private set; }

    // Call when every module has applied its patches.
    internal static void TryApply(Harmony harmony)
    {
        try
        {
            Apply(harmony);
        }
        catch (Exception e)
        {
            IsWarningPending = true;
            WipLog.Error("The governor choice of Harvest And Production could not be turned off.", e);
        }
    }

    private static void Apply(Harmony harmony)
    {
        MethodInfo? target = AccessTools.Method(typeof(ClanVariablesCampaignBehavior), TargetMethodName);
        HarmonyLib.Patches? patches = target == null ? null : Harmony.GetPatchInfo(target);
        if (patches == null) return;

        List<Patch> unknown = [];
        AddOwn(patches.Postfixes, unknown);
        AddOwn(patches.Transpilers, unknown);
        AddOwn(patches.Finalizers, unknown);

        List<Patch> prefixes = [];
        AddOwn(patches.Prefixes, prefixes);
        for (int i = 0; i < prefixes.Count; i++)
        {
            MethodInfo method = prefixes[i].PatchMethod;
            if (!method.IsStatic || method.ReturnType != typeof(bool))
            {
                unknown.Add(prefixes[i]);
                continue;
            }
            harmony.Patch(method, prefix: new HarmonyMethod(typeof(HarvestAndProductionCompat), nameof(Prefix)));
            WipLog.Info($"Harvest And Production found: its governor choice ({Describe(method)}) is off while \"AI Clans Appoint Proper Governors\" is on.");
        }

        if (unknown.Count == 0) return;
        IsWarningPending = true;
        for (int i = 0; i < unknown.Count; i++)
            WipLog.Warn($"Harvest And Production changed: {Describe(unknown[i].PatchMethod)} on {TargetMethodName} could not be turned off.");
    }

    private static void AddOwn(IEnumerable<Patch> patches, List<Patch> own)
    {
        foreach (Patch patch in patches)
            if (patch.owner == ModName || patch.PatchMethod.DeclaringType?.Assembly.GetName().Name == ModName) own.Add(patch);
    }

    private static string Describe(MethodInfo method) => method.DeclaringType?.FullName + "." + method.Name;

    // Its patch then returns true: go on with the next patches and vanilla.
    private static bool Prefix(ref bool __result)
    {
        if (!ModSettings.AiGovernors) return true;
        __result = true;
        return false;
    }

    // The one message on screen, once per start of the game. Waits until time runs, so it isn't lost behind the loading screen.
    internal static void OnTick(float dt)
    {
        if (!IsWarningPending || dt <= 0f || !ModSettings.AiGovernors) return;
        IsWarningPending = false;
        InformationManager.DisplayMessage(new InformationMessage(Texts.GovernorConflict().ToString()));
    }
}
