using System;
using System.Collections.Generic;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;

namespace WanderersInParties.Compatibility
{
    /// <summary>
    /// Soft-dependency bridge to "Bannerlord Expanded - Settlement Interactions / Inns" mod.
    /// Reads/removes village wanderers from that mod's private InnWanderersBehavior dictionary
    /// via cached reflection. All failures silently disable the bridge so the rest of the mod
    /// continues to work whether or not BE Inns is installed.
    ///
    /// Reflection is required because the target field/method are private members of code we
    /// do not own and there is no public API. FieldInfo/MethodInfo are cached on first
    /// successful resolution so per-call cost is just one GetValue + dictionary lookup.
    /// </summary>
    internal static class BEInnsCompat
    {
        private const string BehaviorTypeName =
            "BannerlordExpanded.SettlementInteractions.Inns.Behaviors.InnWanderersBehavior";

        private static bool _resolved;
        private static bool _available;

        private static FieldInfo? _dictField;       // _existingVillageWanderers
        private static MethodInfo? _removeMethod;   // RemoveHeroFromWandererList(Village, Hero)
        private static MethodInfo? _getBehaviorGeneric;

        public static bool IsAvailable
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
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    try
                    {
                        behaviorType = asm.GetType(BehaviorTypeName, throwOnError: false);
                        if (behaviorType != null) break;
                    }
                    catch { /* ignore single-assembly failures */ }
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
            }
            catch
            {
                _available = false;
            }
        }

        private static CampaignBehaviorBase? GetBehavior()
        {
            EnsureResolved();
            if (!_available || Campaign.Current == null) return null;

            try
            {
                var declaringType = _dictField!.DeclaringType!;

                // Cache the generic method definition for Campaign.GetCampaignBehavior<T>()
                if (_getBehaviorGeneric == null)
                {
                    var method = typeof(Campaign).GetMethod(
                        "GetCampaignBehavior",
                        BindingFlags.Instance | BindingFlags.Public);
                    if (method == null || !method.IsGenericMethodDefinition)
                    {
                        _available = false;
                        return null;
                    }
                    _getBehaviorGeneric = method;
                }

                var closed = _getBehaviorGeneric.MakeGenericMethod(declaringType);
                return closed.Invoke(Campaign.Current, null) as CampaignBehaviorBase;
            }
            catch
            {
                _available = false;
                return null;
            }
        }

        /// <summary>
        /// Returns a snapshot copy of BE's wanderers for the given village (or empty list).
        /// </summary>
        public static List<Hero> GetVillageWanderers(Village village)
        {
            var result = new List<Hero>();
            var behavior = GetBehavior();
            if (behavior == null || village == null) return result;

            try
            {
                var dict = _dictField!.GetValue(behavior) as Dictionary<Village, List<Hero>>;
                if (dict != null && dict.TryGetValue(village, out var list) && list != null)
                {
                    // Snapshot so callers can mutate the source via RemoveFromPool safely.
                    for (int i = 0; i < list.Count; i++)
                        result.Add(list[i]);
                }
            }
            catch
            {
                // Disable on first hard failure to avoid spamming exceptions.
                _available = false;
            }
            return result;
        }

        /// <summary>
        /// Invokes BE's own private RemoveHeroFromWandererList so the wanderer is taken
        /// out of the village pool the exact same way BE does it internally.
        /// </summary>
        public static void RemoveFromPool(Village village, Hero hero)
        {
            var behavior = GetBehavior();
            if (behavior == null || village == null || hero == null) return;

            try
            {
                _removeMethod!.Invoke(behavior, new object[] { village, hero });
            }
            catch
            {
                _available = false;
            }
        }
    }
}