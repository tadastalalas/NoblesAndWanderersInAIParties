using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Compat;

// WIP-FEATURE: Bellum Civile hostages are never moved into or out of parties | gate: Bellum Civile installed and its public BellumIntegration.GetHostageStatus present (probed; missing in older builds = no hostages known)
internal static class BellumCompat
{
    private const string IntegrationTypeName = "BellumCivile.BellumIntegration";
    private const string HostageStatusMethodName = "GetHostageStatus";

    private static bool _resolved;
    private static MethodInfo? _getHostageStatus;
    private static bool _callFailureLogged;

    // Non-null status = a reservation, pledge or custody Bellum Civile tracks. A failing call counts as hostage (never move).
    internal static bool IsHostage(Hero hero)
    {
        Resolve();
        if (_getHostageStatus == null || hero == null) return false;
        try
        {
            return _getHostageStatus.Invoke(null, [hero]) != null;
        }
        catch (Exception ex)
        {
            if (!_callFailureLogged)
            {
                _callFailureLogged = true;
                WipLog.Error("Bellum Civile GetHostageStatus failed; heroes are treated as hostages (not moved).", ex);
            }
            return true;
        }
    }

    private static void Resolve()
    {
        if (_resolved) return;
        _resolved = true;

#pragma warning disable BHA0003
        Type? integration = AccessTools.TypeByName(IntegrationTypeName);
#pragma warning restore BHA0003
        if (integration == null) return;

        MethodInfo? method = AccessTools.Method(integration, HostageStatusMethodName, [typeof(Hero)]);
        if (method == null || !method.IsStatic || method.ReturnType == typeof(void))
        {
            WipLog.Warn("Bellum Civile found without a static " + HostageStatusMethodName + "(Hero); its hostages are not recognized.");
            return;
        }

        _getHostageStatus = method;
        if (WipLog.IsDebugEnabled) WipLog.Debug("Bellum Civile hostage status API found.");
    }
}
