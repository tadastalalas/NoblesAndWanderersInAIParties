using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Patches
{
    /// <summary>
    /// Soft-dependency compatibility patch for
    /// Bannerlord Expanded - Settlement Interactions (Inn Module).
    ///
    /// Patches InnWanderersBehavior.CreateHeroForVillage to fix two issues:
    ///
    ///   1. Portrait bug (unconditional):
    ///      BE creates heroes in CharacterStates.NotSpawned and only activates
    ///      them when the player enters the inn. The encounter system that
    ///      normally sets hero.HasMet = true never fires for these heroes, so
    ///      their portraits appear as black silhouettes on the first visit.
    ///      Fix: hero.HasMet = true at creation time.
    ///
    ///   2. Culture mismatch (gated on TavernCultureMatch MCM setting):
    ///      BE picks from all wanderer templates with no culture filter.
    ///      Fix: filter the pool to the village's culture before selection,
    ///      with a full-pool fallback if no matching template exists.
    ///
    /// Registered at runtime via AccessTools — zero compile-time dependency on BE.
    /// Traverse is used for BE's private members (Rule 4: external code).
    ///
    /// Performance: CreateHeroForVillage runs only during RefreshWanderers
    /// (new game, weekly tick if auto-refresh is on, or manual MCM button) —
    /// the Traverse overhead is negligible at that frequency.
    /// </summary>
    internal static class BESICompatibilityPatch
    {
        internal static void TryApply(Harmony harmony)
        {
            // Soft dependency: resolve BE's type at runtime only.
            // If BESI is not installed the type is null and we do nothing.
            var type = AccessTools.TypeByName(
                "BannerlordExpanded.SettlementInteractions.Inns.Behaviors.InnWanderersBehavior");

            if (type == null)
                return;

            var original = AccessTools.Method(type, "CreateHeroForVillage");
            var prefix   = new HarmonyMethod(
                AccessTools.Method(typeof(BESICompatibilityPatch), nameof(Prefix)));

            harmony.Patch(original, prefix: prefix);
        }

        // __instance is object because we have no compile-time reference to BE.
        // Village is a vanilla type so it can be used directly.
        private static bool Prefix(object __instance, Village village)
        {
            try
            {
                var traverse = Traverse.Create(__instance);

                // _allCompanionTemplates is private in BE — Traverse required.
                var allTemplates = traverse
                    .Field<List<CharacterObject>>("_allCompanionTemplates")
                    .Value;

                if (allTemplates == null || allTemplates.Count == 0)
                    return true; // pool not ready — fall back to BE

                // ── Culture matching ─────────────────────────────────────────
                // Conditional on MCM setting; portrait fix below is unconditional.
                List<CharacterObject> pool;

                if (MCMSettings.Instance?.TavernCultureMatch == true)
                {
                    var culture = village.Settlement.Culture;
                    pool = allTemplates.Where(t => t.Culture == culture).ToList();

                    if (pool.Count == 0)
                        pool = allTemplates; // no template of this culture — use any
                }
                else
                {
                    pool = allTemplates;
                }

                var template = pool[MBRandom.RandomInt(pool.Count)];

                // ── Hero creation ────────────────────────────────────────────
                // Replicates BE's original flow exactly.
                var hero = HeroCreator.CreateSpecialHero(
                    template,
                    village.Settlement,
                    null,
                    null,
                    Campaign.Current.Models.AgeModel.HeroComesOfAge + MBRandom.RandomInt(27));

                // AdjustEquipmentImp is private in BE — Traverse required.
                traverse.Method("AdjustEquipmentImp", new[] { typeof(Equipment) })
                        .GetValue(hero.BattleEquipment);

                traverse.Method("AdjustEquipmentImp", new[] { typeof(Equipment) })
                        .GetValue(hero.CivilianEquipment);

                hero.SetNewOccupation(Occupation.Wanderer);

                // ── Portrait fix ─────────────────────────────────────────────
                // BE keeps heroes in NotSpawned state until the player enters the
                // inn, so the encounter system that normally sets HasMet = true
                // never fires. Result: black silhouette portrait on first visit.
                // Setting HasMet = true here is unconditional — it is a bug fix.
                // HasMet has a private setter that also fires OnPlayerMetHero —
                // the correct way to mark a hero as met. Use AccessTools to invoke it.
                AccessTools.Property(typeof(Hero), "HasMet").SetValue(hero, true);

                hero.ChangeState(Hero.CharacterStates.NotSpawned);

                // AddHeroToWandererList is private in BE — Traverse required.
                traverse.Method("AddHeroToWandererList",
                                new[] { typeof(Village), typeof(Hero) })
                        .GetValue(village, hero);

                return false; // skip BE's original implementation
            }
            catch
            {
                // Safety net: if anything goes wrong (e.g. BE updates and renames
                // a private member) we fall back to BE's original behaviour rather
                // than silently swallowing the error.
                return true;
            }
        }
    }
}