using System;
using System.Collections.Generic;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Compat;

// WIP-FEATURE: AI lords hire wanderers from BE-SI village inns | gate: BE-SI "Settlement Interactions" installed (callers apply their own settings)
internal static class BEInnsCompat
{
    internal const string BehaviorTypeName =
        "BannerlordExpanded.SettlementInteractions.Inns.Behaviors.InnWanderersBehavior";

    private static bool _resolved;
    private static bool _available;

    private static FieldInfo? _dictField;
    private static MethodInfo? _removeMethod;
    private static MethodInfo? _getBehaviorGeneric;

    internal static bool IsAvailable
    {
        get
        {
            EnsureResolved();
            return _available;
        }
    }

    private static void EnsureResolved()
    {
        if (_resolved) return;
        _resolved = true;

        try
        {
            Type? behaviorType = null;
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    behaviorType = asm.GetType(BehaviorTypeName, throwOnError: false);
                    if (behaviorType != null) break;
                }
                catch { }
            }

            if (behaviorType == null)
                return;

            _dictField = behaviorType.GetField(
                "_existingVillageWanderers",
                BindingFlags.Instance | BindingFlags.NonPublic);

            _removeMethod = behaviorType.GetMethod(
                "RemoveHeroFromWandererList",
                BindingFlags.Instance | BindingFlags.NonPublic);

            _available = _dictField != null && _removeMethod != null;
            if (!_available)
                WipLog.Warn("BE-SI InnWanderersBehavior changed; village inn wanderers are not used.");
        }
        catch (Exception ex)
        {
            _available = false;
            WipLog.Error("BE-SI InnWanderersBehavior lookup failed.", ex);
        }
    }

    private static CampaignBehaviorBase? GetBehavior()
    {
        EnsureResolved();
        if (!_available || Campaign.Current == null) return null;

        try
        {
            Type declaringType = _dictField!.DeclaringType!;

            if (_getBehaviorGeneric == null)
            {
                MethodInfo? method = typeof(Campaign).GetMethod(
                    "GetCampaignBehavior",
                    BindingFlags.Instance | BindingFlags.Public);
                if (method == null || !method.IsGenericMethodDefinition)
                {
                    _available = false;
                    WipLog.Warn("Campaign.GetCampaignBehavior<T> not found; BE-SI village inn wanderers are not used.");
                    return null;
                }
                _getBehaviorGeneric = method;
            }

            MethodInfo closed = _getBehaviorGeneric.MakeGenericMethod(declaringType);
            return closed.Invoke(Campaign.Current, null) as CampaignBehaviorBase;
        }
        catch (Exception ex)
        {
            _available = false;
            WipLog.Error("BE-SI InnWanderersBehavior access failed.", ex);
            return null;
        }
    }

    internal static List<Hero> GetVillageWanderers(Village village)
    {
        List<Hero> result = [];
        CampaignBehaviorBase? behavior = GetBehavior();
        if (behavior == null || village == null) return result;
        try
        {
            if (_dictField!.GetValue(behavior) is Dictionary<Village, List<Hero>> dict
                && dict.TryGetValue(village, out List<Hero>? list) && list != null)
                result.AddRange(list);
        }
        catch (Exception ex)
        {
            _available = false;
            WipLog.Error("BE-SI village wanderer list read failed.", ex);
        }
        return result;
    }

    internal static void RemoveFromPool(Village village, Hero hero)
    {
        CampaignBehaviorBase? behavior = GetBehavior();
        if (behavior == null || village == null || hero == null) return;

        try
        {
            _removeMethod!.Invoke(behavior, [village, hero]);
        }
        catch (Exception ex)
        {
            _available = false;
            WipLog.Error("BE-SI RemoveHeroFromWandererList failed.", ex);
        }
    }
}
