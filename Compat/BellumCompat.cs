using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Compat;

// WIP-FEATURE: Bellum Civile hostages are never moved into or out of parties | gate: Bellum Civile installed and its public BellumIntegration.GetHostageStatus present (probed; missing in older builds = no hostages known)
// WIP-FEATURE: A hired wanderer leads a party only when Bellum Civile's clan can pay for him, and a party Bellum Civile retires gets no new leader | gate: Bellum Civile installed and its LordshipBehavior present and ready (probed; missing = no such check)
// WIP-FEATURE: Bellum Civile's loyalty system decides when a companion of the player leaves over a bad relation, see BadRelationRule | gate: Bellum Civile installed and its public BellumIntegration.IsCompanionLoyaltyEnabled present (probed; missing = no loyalty system)
// WIP-FEATURE: A free wanderer with a family is never hired without them, moved or removed; Bellum Civile takes care of the family | gate: Bellum Civile installed and its public BellumIntegration.GetRetainerHousehold present (probed; missing = no families known)
internal static class BellumCompat
{
    // The id of Bellum Civile's Harmony patches.
    internal const string HarmonyId = "com.bellumcivile.patch";

    private const string IntegrationTypeName = "BellumCivile.BellumIntegration";
    private const string HostageStatusMethodName = "GetHostageStatus";
    private const string LoyaltyEnabledMethodName = "IsCompanionLoyaltyEnabled";
    private const string HouseholdMethodName = "GetRetainerHousehold";

    private static bool _resolved;
    private static MethodInfo? _getHostageStatus;
    private static bool _callFailureLogged;
    private static Func<bool>? _isLoyaltyEnabled;
    private static Func<Hero, IEnumerable<Hero>>? _getHousehold;

    private const string LordshipTypeName = "BellumCivile.Behaviors.LordshipBehavior";

    private static bool _lordshipResolved;
    private static MethodInfo? _getInstance;
    private static MethodInfo? _getReady;
    private static MethodInfo? _getCommanderPreference; // returns an enum, 0 = Unavailable: the clan can't pay for him
    private static MethodInfo? _ensureCommandSupport;   // signs and pays; false = refused
    private static MethodInfo? _blocksReplacement;
    private static bool _lordshipFailureLogged;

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

    // Null without Bellum Civile, or with a version that has no loyalty system.
    internal static bool? IsLoyaltyEnabled()
    {
        Resolve();
        if (_isLoyaltyEnabled == null) return null;
        try
        {
            return _isLoyaltyEnabled();
        }
        catch (Exception ex)
        {
            _isLoyaltyEnabled = null;
            WipLog.Error($"Bellum Civile {LoyaltyEnabledMethodName} failed; not asked again.", ex);
            return null;
        }
    }

    // The spouse and children who wait for work together with a wanderer without a clan.
    internal static List<Hero> GetFreeFamily(Hero hero)
    {
        List<Hero> family = [];
        Resolve();
        if (_getHousehold == null || hero == null || hero.Clan != null) return family;
        try
        {
            foreach (Hero member in _getHousehold(hero))
            {
                if (member != null && member != hero) family.Add(member);
            }
            return family;
        }
        catch (Exception ex)
        {
            _getHousehold = null;
            WipLog.Error($"Bellum Civile {HouseholdMethodName} failed; families of free wanderers are not known any more.", ex);
            return family;
        }
    }

    // No side effects.
    internal static bool CanLead(Hero hero) =>
        GetLordship() is not object lordship || Convert.ToInt32(InvokeLordship(_getCommanderPreference!, lordship, hero) ?? 0) != 0;

    // Signs and pays for him where Bellum Civile asks for it. Call right before he gets the party, while he is still free or a rider.
    internal static bool TrySupport(Hero hero) =>
        GetLordship() is not object lordship || InvokeLordship(_ensureCommandSupport!, lordship, hero) is true;

    // True while Bellum Civile retires this party itself: it must get no new leader.
    internal static bool IsRetiring(MobileParty party) =>
        GetLordship() is object lordship && InvokeLordship(_blocksReplacement!, lordship, party) is true;

    // Null without Bellum Civile, or while its lordship system is not ready.
    private static object? GetLordship()
    {
        ResolveLordship();
        if (_getInstance == null) return null;
        try
        {
            object? lordship = _getInstance.Invoke(null, null);
            return lordship != null && _getReady!.Invoke(lordship, null) is true ? lordship : null;
        }
        catch (Exception ex)
        {
            LogLordshipFailure(ex);
            return null;
        }
    }

    private static object? InvokeLordship(MethodInfo method, object lordship, object argument)
    {
        try
        {
            return method.Invoke(lordship, [argument]);
        }
        catch (Exception ex)
        {
            LogLordshipFailure(ex);
            return null;
        }
    }

    private static void LogLordshipFailure(Exception ex)
    {
        if (_lordshipFailureLogged) return;
        _lordshipFailureLogged = true;
        WipLog.Error("Bellum Civile's lordship system failed; its hired wanderers get no parties.", ex);
    }

    private static void ResolveLordship()
    {
        if (_lordshipResolved) return;
        _lordshipResolved = true;

#pragma warning disable BHA0003
        Type? lordship = AccessTools.TypeByName(LordshipTypeName);
#pragma warning restore BHA0003
        if (lordship == null) return;

        MethodInfo? getInstance = AccessTools.PropertyGetter(lordship, "Instance");
        _getReady = AccessTools.PropertyGetter(lordship, "Ready");
        _getCommanderPreference = AccessTools.Method(lordship, "GetNpcCommanderPreference", [typeof(Hero)]);
        _ensureCommandSupport = AccessTools.Method(lordship, "EnsureNpcCommandSupport", [typeof(Hero)]);
        _blocksReplacement = AccessTools.Method(lordship, "BlocksNativeRetirementReplacement", [typeof(MobileParty)]);
        if (getInstance == null || _getReady == null || _getCommanderPreference == null || _ensureCommandSupport == null || _blocksReplacement == null)
        {
            WipLog.Warn("Bellum Civile found, but its lordship system changed; hired wanderers get parties without asking it.");
            return;
        }

        _getInstance = getInstance;
        if (WipLog.IsDebugEnabled) WipLog.Debug("Bellum Civile lordship system found.");
    }

    private static void Resolve()
    {
        if (_resolved) return;
        _resolved = true;

#pragma warning disable BHA0003
        Type? integration = AccessTools.TypeByName(IntegrationTypeName);
#pragma warning restore BHA0003
        if (integration == null) return;

        // Newer than the hostage call: v1.5.10 does not have them.
        _isLoyaltyEnabled = Bind<Func<bool>>(integration, LoyaltyEnabledMethodName, Type.EmptyTypes);
        _getHousehold = Bind<Func<Hero, IEnumerable<Hero>>>(integration, HouseholdMethodName, [typeof(Hero)]);

        MethodInfo? method = AccessTools.Method(integration, HostageStatusMethodName, [typeof(Hero)]);
        if (method == null || !method.IsStatic || method.ReturnType == typeof(void))
        {
            WipLog.Warn("Bellum Civile found without a static " + HostageStatusMethodName + "(Hero); its hostages are not recognized.");
            return;
        }

        _getHostageStatus = method;
        if (WipLog.IsDebugEnabled) WipLog.Debug("Bellum Civile hostage status API found.");
    }

    private static T? Bind<T>(Type type, string name, Type[] parameters) where T : Delegate
    {
        T? call = AccessTools.Method(type, name, parameters) is { IsStatic: true } method
            ? Delegate.CreateDelegate(typeof(T), method, throwOnBindFailure: false) as T
            : null;
        WipLog.Info($"Bellum Civile {name}: {(call != null ? "found" : "not in this version")}.");
        return call;
    }
}
