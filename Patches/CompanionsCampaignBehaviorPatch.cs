using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Tavern wanderer count (min/max per town) | gate: setting:TavernSpawn | Postfix: vanilla target is 0.6 × towns; replaced by the min/max average × towns
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "get__desiredTotalCompanionCount")]
internal static class CompanionsCampaignBehaviorDesiredTotalCompanionCountPatch
{
    private static void Postfix(ref float __result)
    {
        if (!ModSettings.TavernSpawn) return;
        int minWanderers = ModSettings.MinTavernWanderers;
        int maxWanderers = ModSettings.MaxTavernWanderers;
        if (maxWanderers != 0 && minWanderers <= maxWanderers)
        {
            int desired = (minWanderers + maxWanderers) / 2;
            __result = (float)(desired * Town.AllTowns.Count);
        }
    }
}

// WIP-FEATURE: New game skips vanilla's initial wanderer spawn; culture-matched tavern wanderers at new game | gate: setting:TavernSpawn (Prefix), setting:TavernCultureMatch (Postfix) | Prefix+Postfix: vanilla's spawn loop would run past the town list with our larger target; free wanderers are then moved to a town of their culture
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "OnNewGameCreated")]
internal static class CompanionsCampaignBehaviorOnNewGameCreatedPatch
{
    private static readonly MethodInfo? InitializeTemplates =
        AccessTools.Method(typeof(CompanionsCampaignBehavior), "InitializeCompanionTemplateList");

    // Replaces vanilla: only the template list is initialized, vanilla's spawn loop is skipped.
    private static bool Prefix(CompanionsCampaignBehavior __instance)
    {
        if (!ModSettings.TavernSpawn) return true;
        if (ModSettings.MinTavernWanderers > ModSettings.MaxTavernWanderers) return true;
        if (ModSettings.MaxTavernWanderers <= 0) return true;
        InitializeTemplates?.Invoke(__instance, null);
        return false; // vanilla's spawn loop would run past the town list with our larger target
    }

    private static void Postfix()
    {
        if (!ModSettings.TavernCultureMatch)
            return;

        // At this point Hero.MainHero has no CurrentSettlement yet; the
        // null-safe ?. in FindCultureMatchingTown handles that correctly.
        foreach (Hero hero in Hero.AllAliveHeroes)
        {
            if (!hero.IsWanderer || hero.CompanionOf != null)
                continue;

            Settlement? current = hero.CurrentSettlement;
            if (current == null || current.Culture == hero.Culture)
                continue; // already in the right culture town

            Settlement? destination = FindCultureMatchingTown(hero);
            if (destination == null)
                continue; // no matching town available, leave as-is

            LeaveSettlementAction.ApplyForCharacterOnly(hero);
            EnterSettlementAction.ApplyForCharacterOnly(hero, destination);
        }
    }

    private static Settlement? FindCultureMatchingTown(Hero wanderer)
    {
        Settlement? playerSettlement = Hero.MainHero?.CurrentSettlement;

        Town? match = Town.AllTowns.GetRandomElementWithPredicate(t =>
            t.Culture == wanderer.Culture
            && t.Settlement != playerSettlement
            && t.Settlement.SiegeEvent == null);

        return match?.Settlement;
    }
}

// WIP-FEATURE: Only wanderer templates with a backstory are used | gate: always | Postfix: drops story/DLC templates without "prebackstory" text (their tavern dialog breaks) from vanilla's template pools
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "InitializeCompanionTemplateList")]
internal static class CompanionsCampaignBehaviorInitializeCompanionTemplateListPatch
{
    // Key type is a private nested enum, so read it as non-generic IDictionary (Dictionary<,> implements it).
    private static readonly FieldInfo? TemplatesField =
        AccessTools.Field(typeof(CompanionsCampaignBehavior), "_companionsOfTemplates");

    private static void Postfix(CompanionsCampaignBehavior __instance)
    {
        if (__instance == null || TemplatesField?.GetValue(__instance) is not IDictionary templatesByType)
            return;

        foreach (object value in templatesByType.Values)
        {
            if (value is List<CharacterObject> templates)
                templates.RemoveAll(t => !GameTexts.TryGetText(VanillaIds.PreBackstoryText, out _, t.StringId));
        }
    }
}

// WIP-FEATURE: Wanderer Continuity / Keep met wanderers | gate: setting:WandererContinuity, setting:KeepMetWanderers | Prefix: vanilla removes a random free wanderer daily; skipped entirely or replaced to spare met ones
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "TryKillCompanion")]
internal static class CompanionsCampaignBehaviorTryKillCompanionPatch
{
    private static bool Prefix(HashSet<CharacterObject> ____aliveCompanionTemplates)
    {
        if (ModSettings.WandererContinuity)
            return false;

        if (!ModSettings.KeepMetWanderers || ____aliveCompanionTemplates == null)
            return true;

        if (MBRandom.RandomFloat > Balance.Companions.VanillaKillChance || ____aliveCompanionTemplates.Count == 0)
            return false;

        int pick = MBRandom.RandomInt(____aliveCompanionTemplates.Count);
        CharacterObject? template = null;
        foreach (CharacterObject t in ____aliveCompanionTemplates)
        {
            if (pick-- == 0)
            {
                template = t;
                break;
            }
        }

        // Vanilla takes the first hero of the template; skip met ones so an unmet duplicate can still go.
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        Hero? hero = null;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (h.Template == template && h.IsWanderer && !h.HasMet)
            {
                hero = h;
                break;
            }
        }

        if (hero != null && hero.CompanionOf == null
                         && (hero.CurrentSettlement == null || hero.CurrentSettlement != Hero.MainHero?.CurrentSettlement))
            KillCharacterAction.ApplyByRemove(hero, false, true);

        return false;
    }
}

// WIP-FEATURE: Wanderer Continuity | gate: setting:WandererContinuity | Prefix: vanilla spawns daily; continuity adds wanderers only once a year
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "TrySpawnNewCompanion")]
internal static class CompanionsCampaignBehaviorTrySpawnNewCompanionPatch
{
    private static bool Prefix() => !ModSettings.WandererContinuity;
}

// WIP-FEATURE: Culture-matched tavern wanderers | gate: setting:TavernCultureMatch | Prefix: vanilla swaps wanderers between random towns; replaced by a move into a town of the wanderer's culture
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "SwapCompanions")]
internal static class CompanionsCampaignBehaviorSwapCompanionsPatch
{
    private static bool Prefix()
    {
        if (!ModSettings.TavernCultureMatch)
            return true;

        CultureAwareMove();
        return false;
    }

    private static void CultureAwareMove()
    {
        // Collect every free wanderer across all towns into a flat list.
        List<(Hero Hero, Settlement Source)> candidates = [];
        foreach (Town town in Town.AllTowns)
        {
            foreach (Hero hero in town.Settlement.HeroesWithoutParty)
            {
                if (hero.IsWanderer && hero.CompanionOf == null && town.Settlement.Culture != hero.Culture)
                    candidates.Add((hero, town.Settlement));
            }
        }

        if (candidates.Count == 0)
            return;

        // Pick one at random; mirrors vanilla's random selection behavior.
        (Hero wanderer, Settlement source) = candidates[MBRandom.RandomInt(candidates.Count)];

        Settlement? playerSettlement = Hero.MainHero?.CurrentSettlement;

        // Find a culture-matching destination that is not the source, not the
        // player's current settlement, and not under siege.
        Town? destination = Town.AllTowns.GetRandomElementWithPredicate(t =>
            t.Culture == wanderer.Culture
            && t.Settlement != source
            && t.Settlement != playerSettlement
            && t.Settlement.SiegeEvent == null);

        if (destination == null)
            return; // no valid town of this culture, leave wanderer in place

        LeaveSettlementAction.ApplyForCharacterOnly(wanderer);
        EnterSettlementAction.ApplyForCharacterOnly(wanderer, destination.Settlement);
    }
}

// WIP-FEATURE: Culture-matched tavern wanderers | gate: setting:TavernCultureMatch | Prefix: vanilla picks a template of any culture; replaced by a pick from the settlement's culture
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "CreateCompanionAndAddToSettlement")]
internal static class CompanionsCampaignBehaviorCreateCompanionAndAddToSettlementPatch
{
    private static readonly bool BECompanionsExpandedPresent =
        AccessTools.TypeByName(
            "BannerlordExpanded.CompanionExpanded.SpawnWanderers.Behaviors.SpawnCompanionsBehavior") != null;

    private static bool Prefix(CompanionsCampaignBehavior __instance, Settlement settlement)
    {
        if (!ModSettings.TavernCultureMatch)
            return true; // setting off: vanilla/BE behavior unchanged

        if (__instance == null || settlement?.Culture == null)
            return true;

        Traverse traverse = Traverse.Create(__instance);
        HashSet<CharacterObject>? aliveTemplates = traverse
            .Field<HashSet<CharacterObject>>("_aliveCompanionTemplates")
            .Value;
        if (aliveTemplates == null)
            return true;

        // Culture-filtered template pools. No LINQ: BE-CE refresh calls this
        // in a tight loop (hot path).
        List<CharacterObject> freePool = [];
        List<CharacterObject> fullPool = [];
        MBReadOnlyList<CharacterObject> allCharacters = MBObjectManager.Instance.GetObjectTypeList<CharacterObject>();
        for (int i = 0; i < allCharacters.Count; i++)
        {
            CharacterObject character = allCharacters[i];
            // No prebackstory text = story/DLC template; spawning it breaks the tavern dialog.
            if (!character.IsTemplate
                || character.Occupation != Occupation.Wanderer
                || character.Culture != settlement.Culture
                || !GameTexts.TryGetText(VanillaIds.PreBackstoryText, out _, character.StringId))
                continue;

            fullPool.Add(character);
            if (!aliveTemplates.Contains(character))
                freePool.Add(character);
        }

        if (fullPool.Count == 0)
            return true; // culture has no wanderer templates at all: vanilla fallback (any culture)

        CharacterObject template;
        if (freePool.Count > 0)
            template = freePool[MBRandom.RandomInt(freePool.Count)];
        else if (BECompanionsExpandedPresent)
            template = fullPool[MBRandom.RandomInt(fullPool.Count)]; // duplicate: BE-CE's own norm
        else
            return false; // all culture templates alive: skip today, keep uniqueness

        // Replicates vanilla's body with our culture-matched template,
        // spawning into the CALLER's settlement.
        Settlement bornSettlement =
            Town.AllTowns.GetRandomElementWithPredicate(t => t.Culture == template.Culture)?.Settlement
            ?? Town.AllTowns.GetRandomElement().Settlement;

        Hero hero = HeroCreator.CreateSpecialHero(template, bornSettlement, null, null,
            Campaign.Current.Models.AgeModel.HeroComesOfAge + Balance.Companions.SpawnAgeOffset + MBRandom.RandomInt(Balance.Companions.SpawnAgeRandomRange));
        if (hero == null)
            return false;

        traverse.Method("AdjustEquipments", [typeof(Hero)]).GetValue(hero);
        hero.ChangeState(Hero.CharacterStates.Active);
        EnterSettlementAction.ApplyForCharacterOnly(hero, settlement);

        return false;
    }
}

// WIP-FEATURE: Dead clan wanderers keep their encyclopedia entry | gate: always (employed), setting:WandererContinuity (unemployed) | Prefix: vanilla unregisters dead never-met wanderers; skipped for those, the template is still freed
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "OnHeroKilled")]
internal static class CompanionsCampaignBehaviorOnHeroKilledPatch
{
    private static bool Prefix(CompanionsCampaignBehavior __instance, Hero victim)
    {
        if (victim == null || !victim.IsWanderer || victim.HasMet)
            return true;

        bool employed = victim.CompanionOf != null;
        if (!employed && !ModSettings.WandererContinuity)
            return true;

        if (employed)
            WanderersInPartiesBehavior.Instance?.RecordEmployedDeath(victim);

        Traverse.Create(__instance).Method("RemoveFromAliveCompanions", victim).GetValue();
        return false; // skip vanilla UnregisterDeadHero
    }
}

// WIP-FEATURE: Dead clan wanderers keep their encyclopedia entry | gate: always, setting:WandererContinuity keeps all | Prefix: vanilla wipes every dead wanderer after 40 days and has no per-hero filter point; replaced to purge only anonymous never-met ones
[HarmonyPatch(typeof(CompanionsCampaignBehavior), "WeeklyTick")]
internal static class CompanionsCampaignBehaviorWeeklyTickPatch
{
    private static readonly MethodInfo? UnregisterDeadHero =
        AccessTools.Method(typeof(CampaignObjectManager), "UnregisterDeadHero");

    private static bool Prefix()
    {
        if (ModSettings.WandererContinuity)
            return false; // keep every dead wanderer record

        if (UnregisterDeadHero == null) return true; // API changed: vanilla fallback

        // Snapshot: UnregisterDeadHero removes from DeadOrDisabledHeroes.
        List<Hero> deadHeroes = new(Hero.DeadOrDisabledHeroes);
        for (int i = 0; i < deadHeroes.Count; i++)
        {
            Hero hero = deadHeroes[i];
            if (hero.IsWanderer
                && hero.DeathDay.ElapsedDaysUntilNow >= Balance.Companions.DeadWandererRecordDays
                && !hero.HasMet && hero.Clan == null && hero.CompanionOf == null
                && WanderersInPartiesBehavior.Instance?.DiedWhileEmployed(hero) != true)
            {
                UnregisterDeadHero.Invoke(Campaign.Current.CampaignObjectManager, [hero]);
            }
        }
        return false;
    }
}
