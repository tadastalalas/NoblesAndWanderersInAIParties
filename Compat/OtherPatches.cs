using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Reflection;
using HarmonyLib;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Compat;

// Does another mod decide about a vanilla method that we replace too? Then ours steps aside. Asked when it matters and not once at
// the start: a mod may patch later. Postfixes and finalizers don't replace anything.
internal static class OtherPatches
{
    private static readonly HashSet<MethodBase> Logged = [];

    // except: the Harmony id of a mod whose patch the caller handles himself.
    internal static bool Replace(MethodBase? method, string? except = null)
    {
        if (method == null) return false;
        HarmonyLib.Patches? info = Harmony.GetPatchInfo(method);
        if (info == null) return false;

        string? owner = FindOther(info.Prefixes, except) ?? FindOther(info.Transpilers, except);
        if (owner == null) return false;
        if (Logged.Add(method)) WipLog.Info($"{method.DeclaringType?.Name}.{method.Name} is changed by {owner}: this mod leaves it alone.");
        return true;
    }

    private static string? FindOther(ReadOnlyCollection<Patch> patches, string? except)
    {
        for (int i = 0; i < patches.Count; i++)
        {
            string owner = patches[i].owner;
            if (owner != ModInfo.HarmonyId && owner != except) return owner;
        }
        return null;
    }
}
