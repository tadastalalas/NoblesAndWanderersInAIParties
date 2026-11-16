using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Tavern wanderers kept between min/max per town (culture match, unique wanderers, yearly new wanderers) + MCM refresh/clear buttons | gate: setting:TavernSpawn
internal sealed class TavernManagementService
{
    public void OnDailyTickSettlement(Settlement settlement)
    {
        try
        {
            if (!ModSettings.TavernSpawn || ModSettings.WandererContinuity || settlement == null)
                return;

            if (settlement.IsUnderSiege)
                return;

            if (settlement.IsTown)
                EnforceTavernWandererLimits(settlement);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in DailyTickSettlement", e);
        }
    }

    public void OnNewGameCreated(CampaignGameStarter starter)
    {
        if (!ModSettings.TavernSpawn)
            return;

        foreach (Town town in Town.AllTowns)
            EnforceTavernWandererLimits(town.Settlement, true);
    }

    public void OnDailyTick()
    {
        if (!ModSettings.TavernSpawn || !ModSettings.WandererContinuity)
            return;

        CampaignTime now = CampaignTime.Now;
        if (now.GetSeasonOfYear != CampaignTime.Seasons.Summer || now.GetDayOfSeason != 0)
            return;

        AddYearlyWanderers();
    }

    // Towns below Min first, then below Max; random start so the same towns aren't always first.
    private void AddYearlyWanderers()
    {
        int budget = ModSettings.YearlyNewWanderers;
        int minWant = ModSettings.MinTavernWanderers;
        int maxWant = ModSettings.MaxTavernWanderers;
        MBReadOnlyList<Town> towns = Town.AllTowns;
        if (budget <= 0 || minWant > maxWant || towns.Count == 0)
            return;

        int[] limits = [minWant, maxWant];
        int spawned = 0;
        for (int pass = 0; pass < limits.Length && spawned < budget; pass++)
        {
            int limit = limits[pass];
            int start = MBRandom.RandomInt(towns.Count);
            for (int i = 0; i < towns.Count && spawned < budget; i++)
            {
                Settlement settlement = towns[(start + i) % towns.Count].Settlement;
                if (settlement.IsUnderSiege || GetTavernWanderers(settlement).Count >= limit)
                    continue;

                if (CreateAndPlaceWanderer(settlement))
                    spawned++;
            }
        }

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Yearly wanderers added: {spawned}");
    }

    public void OnGameLoaded(CampaignGameStarter starter)
    {
        try
        {
            if (!ModSettings.TavernSpawn || ModSettings.WandererContinuity)
                return;

            List<Town> towns = new(Town.AllTowns);

            foreach (Town town in towns)
                EnforceTavernWandererLimits(town.Settlement);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnGameLoaded", e);
        }
    }

    private int EnforceTavernWandererLimits(Settlement settlement, bool rollTarget = false)
    {
        try
        {
            int minWant = ModSettings.MinTavernWanderers;
            int maxWant = ModSettings.MaxTavernWanderers;

            if (minWant > maxWant)
                return 0;

            List<Hero> currentWanderers = GetTavernWanderers(settlement);
            int count = currentWanderers.Count;

            if (count > maxWant && !ModSettings.WandererContinuity)
                count -= RemoveExcessWanderers(currentWanderers, count - maxWant);

            int spawned = 0;
            if (count < minWant || rollTarget)
            {
                int target = MBRandom.RandomInt(minWant, maxWant + 1);
                if (count < target)
                    spawned = SpawnMissingWanderers(settlement, target - count);
            }

            if (spawned > 0 && WipLog.IsDebugEnabled)
                WipLog.Debug($"Tavern in {settlement.Name}: Spawned {spawned}");

            return spawned;
        }
        catch (Exception e)
        {
            WipLog.Error("Error in EnforceTavernLimits", e);
            return 0;
        }
    }

    private static int RemoveExcessWanderers(List<Hero> wanderers, int removeCount)
    {
        int removed = 0;
        for (int i = 0; i < wanderers.Count && removed < removeCount; i++)
        {
            Hero victim = wanderers[i];
            if (ModSettings.KeepMetWanderers && victim.HasMet)
                continue;

            if (victim.CurrentSettlement != null)
                LeaveSettlementAction.ApplyForCharacterOnly(victim);

            KillCharacterAction.ApplyByRemove(victim);
            removed++;
        }

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Removed {removed} excess wanderers.");
        return removed;
    }

    private static int SpawnMissingWanderers(Settlement settlement, int spawnCount)
    {
        int spawned = 0;

        for (int i = 0; i < spawnCount; i++)
        {
            if (CreateAndPlaceWanderer(settlement)) spawned++;
        }

        return spawned;
    }

    private static bool CreateAndPlaceWanderer(Settlement settlement)
    {
        CultureObject? preferredCulture = ModSettings.TavernCultureMatch
            ? settlement.Culture
            : null;

        CharacterObject? wandererTemplate = SelectRandomWandererTemplate(preferredCulture);

        if (wandererTemplate == null)
        {
            WipLog.Debug("No wanderer template found!");
            return false;
        }

        Settlement bornSettlement =
            Town.AllTowns.GetRandomElementWithPredicate(
                t => t.Culture == wandererTemplate.Culture)?.Settlement
            ?? settlement;

        Hero hero = HeroCreator.CreateSpecialHero(wandererTemplate, bornSettlement, null, null,
            MBRandom.RandomInt(Campaign.Current.Models.AgeModel.HeroComesOfAge,
                               Campaign.Current.Models.AgeModel.BecomeOldAge));

        if (hero == null)
            return false;

        CompanionsCampaignBehavior vanilla = Campaign.Current.GetCampaignBehavior<CompanionsCampaignBehavior>();
        if (vanilla != null)
            Traverse.Create(vanilla).Method("AdjustEquipments", [typeof(Hero)]).GetValue(hero); // private in vanilla; same call the culture patch already uses

        hero.SetNewOccupation(Occupation.Wanderer);
        hero.ChangeState(Hero.CharacterStates.Active);
        EnterSettlementAction.ApplyForCharacterOnly(hero, settlement);
        return true;
    }

    private static CharacterObject? SelectRandomWandererTemplate(CultureObject? preferredCulture)
    {
        List<CharacterObject> allTemplates = [];
        List<CharacterObject> cultureTemplates = [];
        HashSet<CharacterObject> alive = ModSettings.TavernUniqueWanderers ? GetAliveWandererTemplates() : [];

        foreach (CharacterObject character in MBObjectManager.Instance.GetObjectTypeList<CharacterObject>())
        {
            if (!character.IsTemplate || character.Occupation != Occupation.Wanderer || alive.Contains(character))
                continue;

            // Story/DLC templates (e.g. lore_companion_*) have no backstory texts → broken tavern dialog.
            if (!GameTexts.TryGetText(VanillaIds.PreBackstoryText, out _, character.StringId))
                continue;

            allTemplates.Add(character);

            if (preferredCulture != null && character.Culture == preferredCulture)
                cultureTemplates.Add(character);
        }

        List<CharacterObject> pool = cultureTemplates.Count > 0 ? cultureTemplates : allTemplates;

        return pool.Count > 0
            ? pool[MBRandom.RandomInt(pool.Count)]
            : null;
    }

    private static HashSet<CharacterObject> GetAliveWandererTemplates()
    {
        HashSet<CharacterObject> set = [];
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            // Promoted wanderers are Lords now but still hold the template — keep their face/name unique.
            CharacterObject t = heroes[i].Template;
            if (t != null && t.Occupation == Occupation.Wanderer)
                set.Add(t);
        }
        return set;
    }

    public void RefreshAllTavernWanderers()
    {
        if (Campaign.Current == null) return; // MCM buttons are reachable from the main menu

        int totalCleared = 0, totalSpawned = 0;
        foreach (Town town in Town.AllTowns)
        {
            Settlement settlement = town.Settlement;
            if (!settlement.IsTown) continue;

            int before = GetTavernWanderers(settlement).Count;
            int spawned = EnforceTavernWandererLimits(settlement, true);
            totalSpawned += spawned;
            totalCleared += before + spawned - GetTavernWanderers(settlement).Count;
        }
        InformationManager.DisplayMessage(new InformationMessage(Texts.RefreshDone(totalCleared, totalSpawned).ToString()));
    }

    // Unmet first, then oldest first (stable, same order as OrderBy(HasMet).ThenByDescending(Age)).
    private static List<Hero> GetTavernWanderers(Settlement settlement)
    {
        List<Hero> result = [];
        foreach (Hero hero in settlement.HeroesWithoutParty)
        {
            if (hero.IsWanderer && hero.Clan == null && hero.Issue == null)
                result.Add(hero);
        }

        for (int i = 1; i < result.Count; i++)
        {
            Hero key = result[i];
            int j = i - 1;
            while (j >= 0 && SortsAfter(result[j], key))
            {
                result[j + 1] = result[j];
                j--;
            }
            result[j + 1] = key;
        }
        return result;
    }

    private static bool SortsAfter(Hero a, Hero b) => a.HasMet != b.HasMet ? a.HasMet : a.Age < b.Age;

    public void ClearExcessWanderers()
    {
        if (Campaign.Current == null) return; // MCM buttons are reachable from the main menu

        List<Hero> candidates = Hero.AllAliveHeroes
            .Where(h => h.IsWanderer
                        && (ModSettings.AllClans || h.Clan == null)
                        && h.Clan != Clan.PlayerClan
                        && h.CompanionOf != Clan.PlayerClan
                        && h.Issue == null
                        && !(ModSettings.KeepMetWanderers && h.HasMet)
                        && EligibilityChecker.CanTransferHero(h))
            .ToList();

        int max = ModSettings.MaxTotalWanderers;
        int toRemove = candidates.Count - max;
        if (toRemove <= 0)
        {
            InformationManager.DisplayMessage(new InformationMessage(Texts.ExcessWanderers(candidates.Count, max).ToString()));
            return;
        }

        int removed = 0;
        for (int i = 0; i < toRemove && candidates.Count > 0; i++)
        {
            int idx = MBRandom.RandomInt(candidates.Count);
            Hero victim = candidates[idx];
            candidates.RemoveAt(idx);
            if (victim.CurrentSettlement != null) LeaveSettlementAction.ApplyForCharacterOnly(victim);
            KillCharacterAction.ApplyByRemove(victim);
            removed++;
        }

        InformationManager.DisplayMessage(new InformationMessage(Texts.ClearDone(removed, max).ToString()));
    }
}
