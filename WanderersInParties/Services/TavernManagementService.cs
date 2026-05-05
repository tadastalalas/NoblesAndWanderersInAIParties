using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Core;

namespace WanderersInParties.Services
{
    public class TavernManagementService
    {
        private readonly MCMSettings _settings;

        public TavernManagementService(MCMSettings settings)
        {
            _settings = settings;
        }

        public void OnDailyTickSettlement(Settlement settlement)
        {
            try
            {
                if (!_settings.TavernSpawn || settlement == null)
                    return;

                if (settlement.IsUnderSiege)
                    return;

                if (settlement.IsTown)
                {
                    EnforceTavernWandererLimits(settlement);
                }
            }
            catch (Exception e)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] Error in DailyTickSettlement: {e.Message}")
                );
            }
        }

        public void OnGameLoaded(CampaignGameStarter starter)
        {
            try
            {
                if (!_settings.TavernSpawn)
                    return;

                var towns = Town.AllTowns.ToList();

                foreach (var town in towns)
                {
                    EnforceTavernWandererLimits(town.Settlement);
                }
            }
            catch (Exception e)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] Error in OnGameLoaded: {e.Message}")
                );
            }
        }

        private int EnforceTavernWandererLimits(Settlement settlement)
        {
            try
            {
                int minWant = _settings.MinTavernWanderers;
                int maxWant = _settings.MaxTavernWanderers;

                if (minWant > maxWant)
                    return 0;

                var currentWanderers = GetTavernWanderers(settlement);
                int count = currentWanderers.Count;

                if (count > maxWant)
                {
                    RemoveExcessWanderers(currentWanderers, count - maxWant);
                    count = maxWant;
                }

                int spawned = 0;
                if (count < minWant)
                {
                    spawned = SpawnMissingWanderers(settlement, minWant - count);
                }

                if (_settings.Debug && spawned > 0)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"Tavern in {settlement.Name}: Spawned {spawned}")
                    );
                }

                return spawned;
            }
            catch (Exception e)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"[WIP] Error in EnforceTavernLimits: {e.Message}")
                );
                return 0;
            }
        }

        private List<Hero> GetTavernWanderers(Settlement settlement)
        {
            return settlement.HeroesWithoutParty
                .Where(hero => hero.IsWanderer && hero.Clan == null)
                .OrderByDescending(hero => hero.Age)
                .ToList();
        }

        private void RemoveExcessWanderers(List<Hero> wanderers, int removeCount)
        {
            for (int i = 0; i < removeCount && wanderers.Count > 0; i++)
            {
                var victim = wanderers[0];
                wanderers.RemoveAt(0);

                if (victim.CurrentSettlement != null)
                {
                    LeaveSettlementAction.ApplyForCharacterOnly(victim);
                }

                WanderersInPartiesBehavior.CleanupHeroRoles(victim);
                KillCharacterAction.ApplyByRemove(victim);
            }

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Removed {removeCount} excess wanderers")
                );
            }
        }

        private int SpawnMissingWanderers(Settlement settlement, int spawnCount)
        {
            int spawned = 0;

            for (int i = 0; i < spawnCount; i++)
            {
                CreateAndPlaceWanderer(settlement);
                spawned++;
            }

            return spawned;
        }

        private void CreateAndPlaceWanderer(Settlement settlement)
        {
            CultureObject? preferredCulture = _settings.TavernCultureMatch
                ? settlement.Culture
                : null;

            var wandererTemplate = SelectRandomWandererTemplate(preferredCulture);

            if (wandererTemplate == null)
            {
                if (_settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"[WIP] No wanderer template found!")
                    );
                }
                return;
            }

            var bornSettlement =
                Town.AllTowns.GetRandomElementWithPredicate(
                    t => t.Culture == wandererTemplate.Culture)?.Settlement
                ?? settlement;

            var hero = HeroCreator.CreateSpecialHero(
                wandererTemplate,
                bornSettlement,
                null,
                null,
                MBRandom.RandomInt(
                    Campaign.Current.Models.AgeModel.HeroComesOfAge,
                    Campaign.Current.Models.AgeModel.BecomeOldAge
                )
            );

            hero.SetNewOccupation(Occupation.Wanderer);
            hero.ChangeState(Hero.CharacterStates.Active);
            EnterSettlementAction.ApplyForCharacterOnly(hero, settlement);
        }

        private CharacterObject? SelectRandomWandererTemplate(CultureObject? preferredCulture)
        {
            var allTemplates = new List<CharacterObject>();
            var cultureTemplates = new List<CharacterObject>();

            foreach (var character in MBObjectManager.Instance.GetObjectTypeList<CharacterObject>())
            {
                if (!character.IsTemplate || character.Occupation != Occupation.Wanderer)
                    continue;

                allTemplates.Add(character);

                if (preferredCulture != null && character.Culture == preferredCulture)
                    cultureTemplates.Add(character);
            }

            var pool = cultureTemplates.Count > 0 ? cultureTemplates : allTemplates;

            return pool.Count > 0
                ? pool[MBRandom.RandomInt(pool.Count)]
                : null;
        }

        public void RefreshAllTavernWanderers()
        {
            int totalCleared = 0;
            int totalSpawned = 0;

            foreach (var town in Town.AllTowns)
            {
                var settlement = town.Settlement;

                if (!settlement.IsTown)
                    continue;

                var currentWanderers = GetTavernWanderers(settlement);
                int count = currentWanderers.Count;
                int maxWant = _settings.MaxTavernWanderers;

                if (count > maxWant)
                {
                    totalCleared += count - maxWant;
                }

                totalSpawned += EnforceTavernWandererLimits(settlement);
            }

            InformationManager.DisplayMessage(
                new InformationMessage(
                    new TextObject("{=wp_refresh_done}Cleared {CLEAR} and spawned {SPAWN} wanderers across all towns.")
                        .SetTextVariable("CLEAR", totalCleared)
                        .SetTextVariable("SPAWN", totalSpawned)
                        .ToString()
                )
            );
        }

        public void ClearExcessWanderers()
        {
            var allWanderers = Hero.AllAliveHeroes.Where(h => h.IsWanderer);

            IEnumerable<Hero> countPool = _settings.AllClans
                ? allWanderers
                : allWanderers.Where(h => h.Clan == null);

            int currentCount = countPool.Count();
            int maxAllowed = _settings.MaxTotalWanderers;
            int toRemove = currentCount - maxAllowed;

            if (toRemove <= 0)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        new TextObject("{=wp_excess_wanderers}No excess wanderers to clear ({COUNT}/{MAX}).")
                            .SetTextVariable("COUNT", currentCount)
                            .SetTextVariable("MAX", maxAllowed)
                            .ToString()
                    )
                );
                return;
            }

            IEnumerable<Hero> removalPool = _settings.AllWanderers
                ? allWanderers
                : allWanderers.Where(h => h.Clan == null);

            var candidates = removalPool.ToList();
            var random = new Random();
            int removed = 0;

            for (int i = 0; i < toRemove && candidates.Count > 0; i++)
            {
                int index = random.Next(candidates.Count);
                var victim = candidates[index];
                candidates.RemoveAt(index);

                if (victim.CurrentSettlement != null)
                {
                    LeaveSettlementAction.ApplyForCharacterOnly(victim);
                }

                WanderersInPartiesBehavior.CleanupHeroRoles(victim);
                KillCharacterAction.ApplyByRemove(victim);
                removed++;
            }

            InformationManager.DisplayMessage(
                new InformationMessage(
                    new TextObject("{=wp_clear_done}Cleared {REMOVE} wanderers (kept {MAX}).")
                        .SetTextVariable("REMOVE", removed)
                        .SetTextVariable("MAX", maxAllowed)
                        .ToString()
                )
            );
        }
    }
}