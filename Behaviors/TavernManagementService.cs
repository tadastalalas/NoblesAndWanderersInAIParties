using System;
using System.Collections.Generic;
using System.Linq;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Tavern wanderers: Wanderers Per Town (new game fill; with Wanderer Continuity one new wanderer per kingdom each season in its capital or nearest town below the target, otherwise a daily top-up/trim) + MCM refresh/clear buttons | gate: setting:TavernSpawn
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
                EnforceWanderersPerTown(settlement);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in DailyTickSettlement", e);
        }
    }

    // A new game fills every town to Wanderers Per Town (culture-matched with Culture-Matched Spawns).
    public void OnNewGameCreated(CampaignGameStarter starter)
    {
        if (!ModSettings.TavernSpawn)
            return;

        foreach (Town town in Town.AllTowns)
            EnforceWanderersPerTown(town.Settlement);
    }

    // Wanderer Continuity: on the first day of every season (the caller guards it to once per season) each kingdom gets one new wanderer.
    public void OnSeasonStart()
    {
        if (!ModSettings.TavernSpawn || !ModSettings.WandererContinuity)
            return;

        AddSeasonalWanderers();
    }

    // Into the capital while it has fewer than Wanderers Per Town, else into the kingdom's nearest town below that.
    private void AddSeasonalWanderers()
    {
        int perTown = ModSettings.WanderersPerTown;
        if (perTown <= 0)
            return;

        int spawned = 0;
        foreach (Kingdom kingdom in Kingdom.All)
        {
            if (kingdom.IsEliminated)
                continue;

            Settlement? capital = GetCapital(kingdom);
            if (capital == null)
                continue;

            for (int n = 0; n < Balance.WandererSupply.PerKingdomPerSeason; n++)
            {
                Settlement? target = !capital.IsUnderSiege && GetTavernWanderers(capital).Count < perTown
                    ? capital
                    : SettlementHelper.FindNearestTownToSettlement(capital, MobileParty.NavigationType.All,
                        s => s != capital && s.MapFaction == kingdom && !s.IsUnderSiege && GetTavernWanderers(s).Count < perTown)?.Settlement;
                if (target == null || !CreateAndPlaceWanderer(target))
                    break;
                spawned++;
            }
        }

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Seasonal wanderers added: {spawned}");
    }

    // The ruling clan's home if it is a town the kingdom owns; else the ruling clan's most prosperous town;
    // else the kingdom's initial home if the kingdom still owns it.
    private static Settlement? GetCapital(Kingdom kingdom)
    {
        Clan? ruling = kingdom.RulingClan;
        Settlement? home = ruling?.HomeSettlement;
        if (home != null && home.IsTown && home.MapFaction == kingdom)
            return home;

        Town? best = null;
        if (ruling != null)
        {
            MBReadOnlyList<Town> fiefs = ruling.Fiefs;
            for (int i = 0; i < fiefs.Count; i++)
            {
                Town fief = fiefs[i];
                if (fief.IsTown && fief.Settlement.MapFaction == kingdom && (best == null || fief.Prosperity > best.Prosperity))
                    best = fief;
            }
        }
        if (best != null)
            return best.Settlement;

        Settlement? initial = kingdom.InitialHomeSettlement;
        return initial != null && initial.IsTown && initial.MapFaction == kingdom ? initial : null;
    }

    public void OnGameLoaded(CampaignGameStarter starter)
    {
        try
        {
            if (!ModSettings.TavernSpawn || ModSettings.WandererContinuity)
                return;

            List<Town> towns = new(Town.AllTowns);

            foreach (Town town in towns)
                EnforceWanderersPerTown(town.Settlement);
        }
        catch (Exception e)
        {
            WipLog.Error("Error in OnGameLoaded", e);
        }
    }

    // Fills the tavern up to Wanderers Per Town. Without Wanderer Continuity, extra wanderers are removed too.
    private int EnforceWanderersPerTown(Settlement settlement)
    {
        try
        {
            int target = ModSettings.WanderersPerTown;
            List<Hero> currentWanderers = GetTavernWanderers(settlement);
            int count = currentWanderers.Count;

            if (count > target && !ModSettings.WandererContinuity)
                count -= RemoveExcessWanderers(currentWanderers, count - target);

            int spawned = count < target ? SpawnMissingWanderers(settlement, target - count) : 0;

            if (spawned > 0 && WipLog.IsDebugEnabled)
                WipLog.Debug($"Tavern in {settlement.Name}: Spawned {spawned}");

            return spawned;
        }
        catch (Exception e)
        {
            WipLog.Error("Error in EnforceWanderersPerTown", e);
            return 0;
        }
    }

    private static int RemoveExcessWanderers(List<Hero> wanderers, int removeCount)
    {
        int removed = 0;
        for (int i = 0; i < wanderers.Count && removed < removeCount; i++)
        {
            Hero victim = wanderers[i];
            if ((ModSettings.KeepMetWanderers && victim.HasMet) || Households.HasFreeFamily(victim))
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

        CharacterObject? wandererTemplate = WandererFactory.SelectTemplate(preferredCulture, ModSettings.TavernUniqueWanderers);

        if (wandererTemplate == null)
        {
            WipLog.Debug("No wanderer template found!");
            return false;
        }

        Hero? hero = WandererFactory.Create(wandererTemplate, settlement);
        if (hero == null)
            return false;

        EnterSettlementAction.ApplyForCharacterOnly(hero, settlement);
        return true;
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
            int spawned = EnforceWanderersPerTown(settlement);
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
                        && EligibilityChecker.CanTransferHero(h)
                        && !Households.HasFreeFamily(h) && Households.GetHiredPartner(h) == null)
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
