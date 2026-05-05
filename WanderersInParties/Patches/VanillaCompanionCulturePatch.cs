using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.LinQuick;
using WanderersInParties.Core;

namespace WanderersInParties.Patches
{
    /// <summary>
    /// Patches vanilla CompanionsCampaignBehavior so wanderers are spawned into
    /// and swapped toward culture-matching towns when TavernCultureMatch is on.
    ///
    /// Performance: both patched methods run once per daily tick.
    ///   Traverse overhead at that frequency is negligible.
    ///
    /// Reflection / Traverse is used only on vanilla private members that have no
    /// public equivalent (Rule 4):
    ///   _aliveCompanionTemplates  — private HashSet field
    ///   GetCompanionTemplateToSpawn — private method
    ///   CreateCompanionAndAddToSettlement — private method
    /// </summary>

    // -----------------------------------------------------------------------
    // Patch 1: TrySpawnNewCompanion
    // Vanilla picks a random town, then spawns whatever template in it.
    // We skip vanilla, pick the template first, then find a culture-matching town.
    // If no culture match exists we fall through to vanilla so a spawn never fails.
    // -----------------------------------------------------------------------
    [HarmonyPatch(typeof(CompanionsCampaignBehavior), "TrySpawnNewCompanion")]
    internal static class TrySpawnNewCompanion_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix(CompanionsCampaignBehavior __instance)
        {
            if (MCMSettings.Instance?.TavernCultureMatch != true)
                return true; // setting off — let vanilla run unchanged

            var traverse = Traverse.Create(__instance);

            // Replicate vanilla's guard: don't exceed the desired companion count.
            // _aliveCompanionTemplates is private; Traverse is required.
            // _desiredTotalCompanionCount is just `Town.AllTowns.Count * 0.6f` — inlined.
            var aliveTemplates = traverse
                .Field<HashSet<CharacterObject>>("_aliveCompanionTemplates")
                .Value;

            if ((float)aliveTemplates.Count >= (float)Town.AllTowns.Count * 0.6f)
                return false; // at capacity — match vanilla's early return

            // Get the template through vanilla's own weighted selection.
            var template = traverse
                .Method("GetCompanionTemplateToSpawn")
                .GetValue<CharacterObject>();

            if (template == null)
                return false;

            // Find an eligible town that also matches the template's culture.
            var settlement = FindCultureMatchingSettlement(template);
            if (settlement == null)
                return true; // no culture match — fall back to vanilla

            // Delegate hero creation, equipment adjustment, and alive-template
            // tracking entirely to vanilla's own method.
            traverse
                .Method("CreateCompanionAndAddToSettlement", new[] { typeof(Settlement) })
                .GetValue(settlement);

            return false;
        }

        private static Settlement FindCultureMatchingSettlement(CharacterObject template)
        {
            var playerSettlement = Hero.MainHero?.CurrentSettlement;

            // Vanilla's spread predicate: exclude towns that already have a free
            // unassigned wanderer so wanderers don't pile up in one place.
            var match = Town.AllTowns.GetRandomElementWithPredicate(t =>
                t.Culture == template.Culture
                && t.Settlement != playerSettlement
                && t.Settlement.SiegeEvent == null
                && t.Settlement.HeroesWithoutParty.AllQ(
                    y => !y.IsWanderer || y.CompanionOf != null));

            return match?.Settlement;
        }
    }

    // -----------------------------------------------------------------------
    // Patch 2: SwapCompanions
    // Vanilla randomly exchanges wanderers between two halves of the town list,
    // ignoring culture. We replace the swap with a single culture-aware move:
    // pick a random free wanderer, move them to a culture-matching town.
    // If no matching destination exists the wanderer is left where they are.
    // No Traverse needed — uses only public APIs.
    // -----------------------------------------------------------------------
    [HarmonyPatch(typeof(CompanionsCampaignBehavior), "SwapCompanions")]
    internal static class SwapCompanions_Patch
    {
        [HarmonyPrefix]
        private static bool Prefix()
        {
            if (MCMSettings.Instance?.TavernCultureMatch != true)
                return true; // setting off — let vanilla run unchanged

            CultureAwareMove();
            return false;
        }

        private static void CultureAwareMove()
        {
            // Collect every free wanderer across all towns into a flat list.
            var candidates = new List<(Hero Hero, Settlement Source)>();
            foreach (var town in Town.AllTowns)
            {
                foreach (var hero in town.Settlement.HeroesWithoutParty)
                {
                    if (hero.IsWanderer && hero.CompanionOf == null)
                        candidates.Add((hero, town.Settlement));
                }
            }

            if (candidates.Count == 0)
                return;

            // Pick one at random — mirrors vanilla's random selection behaviour.
            var (wanderer, source) = candidates[MBRandom.RandomInt(candidates.Count)];

            // If the wanderer is already in a culture-matching town leave them alone.
            if (source.Culture == wanderer.Culture)
                return;

            var playerSettlement = Hero.MainHero?.CurrentSettlement;

            // Find a culture-matching destination that is not the source, not the
            // player's current settlement, and not under siege.
            var destination = Town.AllTowns.GetRandomElementWithPredicate(t =>
                t.Culture == wanderer.Culture
                && t.Settlement != source
                && t.Settlement != playerSettlement
                && t.Settlement.SiegeEvent == null);

            if (destination == null)
                return; // no valid town of this culture — leave wanderer in place

            LeaveSettlementAction.ApplyForCharacterOnly(wanderer);
            EnterSettlementAction.ApplyForCharacterOnly(wanderer, destination.Settlement);
        }
    }

    // -----------------------------------------------------------------------
    // Patch 3: OnNewGameCreated
    // Vanilla shuffles all towns and bulk-fills them with wanderers ignoring
    // culture. After vanilla finishes we re-sort every mismatched wanderer
    // into a culture-matching town. Hero creation and alive-template tracking
    // are untouched — we only relocate already-created heroes.
    // No Traverse needed — all APIs used here are public.
    // -----------------------------------------------------------------------
    [HarmonyPatch(typeof(CompanionsCampaignBehavior), "OnNewGameCreated")]
    internal static class OnNewGameCreated_Patch
    {
        [HarmonyPostfix]
        private static void Postfix()
        {
            if (MCMSettings.Instance?.TavernCultureMatch != true)
                return;

            // At this point Hero.MainHero has no CurrentSettlement yet — the
            // null-safe ?. in FindCultureMatchingTown handles that correctly.
            foreach (var hero in Hero.AllAliveHeroes)
            {
                if (!hero.IsWanderer || hero.CompanionOf != null)
                    continue;

                var current = hero.CurrentSettlement;
                if (current == null || current.Culture == hero.Culture)
                    continue; // already in the right culture town

                var destination = FindCultureMatchingTown(hero);
                if (destination == null)
                    continue; // no matching town available — leave as-is

                LeaveSettlementAction.ApplyForCharacterOnly(hero);
                EnterSettlementAction.ApplyForCharacterOnly(hero, destination);
            }
        }

        private static Settlement FindCultureMatchingTown(Hero wanderer)
        {
            var playerSettlement = Hero.MainHero?.CurrentSettlement;

            var match = Town.AllTowns.GetRandomElementWithPredicate(t =>
                t.Culture == wanderer.Culture
                && t.Settlement != playerSettlement
                && t.Settlement.SiegeEvent == null);

            return match?.Settlement;
        }
    }
}