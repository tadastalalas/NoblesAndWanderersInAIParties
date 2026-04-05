using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Services
{
    public class NoblePromotionService
    {
        private readonly MCMSettings _settings;
        private readonly PartyManagementService _partyManagement;
        private readonly EquipmentService _equipmentService;

        public NoblePromotionService(MCMSettings settings, PartyManagementService partyManagement)
        {
            _settings = settings;
            _partyManagement = partyManagement;
            _equipmentService = new EquipmentService(settings);
        }

        public void ProcessNoblesInParties(Clan clan)
        {
            if (!_settings.NoblesParty)
                return;

            int partyLimit = Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier);
            int currentPartyCount = clan.WarPartyComponents.Count;

            if (currentPartyCount > 0)
            {
                RemoveIneligibleNoblesFromParties(clan);
                RemoveNoblesToMeetPartyLimit(clan, partyLimit, currentPartyCount);
            }

            if (currentPartyCount >= partyLimit || _settings.NoblesPartyLimit)
            {
                AssignNoblesToParties(clan);
            }
        }

        private void RemoveIneligibleNoblesFromParties(Clan clan)
        {
            var ineligibleNobles = clan.Heroes
                .Where(h => h.IsActive 
                    && h.IsAlive 
                    && h.GovernorOf == null 
                    && !h.IsPartyLeader 
                    && h.PartyBelongedTo != null 
                    && h.PartyBelongedToAsPrisoner == null 
                    && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge 
                    && h.CharacterObject.Occupation == Occupation.Lord)
                .Where(n => !IsEligibleNoble(n))
                .ToList();

            foreach (var noble in ineligibleNobles)
            {
                RemoveNobleFromParty(noble);

                if (noble.IsWanderer)
                {
                    RemoveFromClan(noble);
                }
            }
        }

        private void RemoveNoblesToMeetPartyLimit(Clan clan, int partyLimit, int currentPartyCount)
        {
            if (currentPartyCount >= partyLimit)
                return;

            var noblesInParties = GetNoblesInParties(clan);
            if (noblesInParties.Count == 0)
                return;

            var noblesCanLead = GetNoblesAvailableToLead(clan);
            var clanLeader = noblesInParties.FirstOrDefault(h => h.IsClanLeader);

            if (ShouldRemoveClanLeaderFromParty(currentPartyCount, partyLimit, clanLeader))
            {
                RemoveNobleFromParty(clanLeader);
                return;
            }

            if (ShouldRemoveNoblesToFreePartySlots(currentPartyCount, partyLimit, noblesInParties, noblesCanLead))
            {
                RemoveNoblesToFreeSlots(noblesInParties, partyLimit, currentPartyCount);
            }
            else if (_settings.NoblesPartyLeave == 3)
            {
                RemoveRandomNobles(noblesInParties);
            }
        }

        private void AssignNoblesToParties(Clan clan)
        {
            var nobles = clan.Heroes
                .Where(h => h.IsActive 
                    && h.IsAlive 
                    && h.GovernorOf == null 
                    && h.PartyBelongedTo == null 
                    && h.PartyBelongedToAsPrisoner == null 
                    && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge 
                    && h.CharacterObject.Occupation == Occupation.Lord)
                .Where(h => IsEligibleNoble(h))
                .OrderByDescending(n => n.GetTraitLevel(DefaultTraits.SergeantCommandSkills))
                .ThenByDescending(n => n.Age)
                .ToList();

            foreach (var noble in nobles)
            {
                if (!_settings.NoblesPartyClanLeader && noble.IsClanLeader)
                    continue;

                if (MBRandom.RandomFloat >= _settings.NoblesPartyChance)
                    continue;

                if (IsOnlyNobleInSettlement(noble))
                    continue;

                _partyManagement.AssignWandererToParty(noble, noble.Clan);

                if (noble.PartyBelongedTo == null)
                    break;
            }
        }

        private bool IsOnlyNobleInSettlement(Hero noble)
        {
            var settlement = noble.CurrentSettlement;

            if (settlement == null)
                return false;

            if (!settlement.IsTown && !settlement.IsCastle)
                return false;

            int otherNoblesInSettlement = settlement.HeroesWithoutParty
                .Count(h => h != noble
                    && h.Clan == noble.Clan
                    && h.IsAlive
                    && h.IsLord
                    && h.CharacterObject.Occupation == Occupation.Lord
                    && h.GovernorOf == null);

            return otherNoblesInSettlement == 0;
        }

        public void ProcessWandererPromotions(Clan clan)
        {
            var wanderers = clan.Heroes
                .Where(h => h.IsAlive
                    && h.HeroState == Hero.CharacterStates.Active
                    && h.CharacterObject.Occupation == Occupation.Wanderer)
                .Distinct()
                .ToList();

            if (wanderers.Count == 0)
                return;

            int current = wanderers.Count;
            int maxWanderers = _settings.MaxWanderersClan + (clan.Tier * _settings.MaxWanderersClanTier);
            int excessWanderers = current - maxWanderers;

            var nobles = clan.Heroes.Where(h => !h.IsChild && h.IsAlive && h.IsLord).ToList();
            int noblesCount = nobles.Count;
            int noblesLimit = _settings.NoblesPerClan + (_settings.NoblesPerClanTier * clan.Tier);

            foreach (var wanderer in wanderers)
            {
                if (excessWanderers > 0)
                {
                    CleanupHeroRoles(wanderer);
                    excessWanderers--;
                    continue;
                }

                if (ShouldPromoteToNoble(noblesCount, noblesLimit))
                {
                    PromoteWandererToNoble(wanderer);
                    noblesCount++;
                    continue;
                }

                if (ShouldFireWanderer(wanderer))
                {
                    CleanupHeroRoles(wanderer);
                    continue;
                }

                TryRejoinParty(wanderer);
                RemoveIneligibleWandererFromParty(wanderer);
            }

            if (_settings.Debug)
            {
                var remainingWanderers = clan.Heroes
                    .Count(h => h.IsWanderer && h.IsAlive && h.CharacterObject.Occupation == Occupation.Wanderer);
                InformationManager.DisplayMessage(
                    new InformationMessage($"Wanderers in {clan.Name}: {remainingWanderers}")
                );
            }
        }

        private bool ShouldPromoteToNoble(int currentNobles, int nobleLimit)
        {
            return MBRandom.RandomFloat < _settings.PromotionChance && currentNobles < nobleLimit;
        }

        private void PromoteWandererToNoble(Hero wanderer)
        {
            // Clear CompanionOf before changing occupation to prevent save corruption
            // on heroes that may have had CompanionOf set by older versions of the mod
            if (wanderer.CompanionOf != null)
                wanderer.CompanionOf = null;

            if (_settings.ChangeName)
            {
                wanderer.SetName(wanderer.FirstName, wanderer.FirstName);
            }

            wanderer.SetNewOccupation(Occupation.Lord);
            _equipmentService.GiveNobleKit(wanderer);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"{wanderer.Name} promoted to noble in {wanderer.Clan.Name}")
                );
            }
        }

        private bool ShouldFireWanderer(Hero wanderer)
        {
            return (MBRandom.RandomFloat < _settings.FiringChance || !IsEligibleWanderer(wanderer)) 
                && CanTransferHero(wanderer);
        }

        private void TryRejoinParty(Hero wanderer)
        {
            if (wanderer.PartyBelongedTo != null)
                return;

            if (wanderer.HeroState != Hero.CharacterStates.Active)
                return;

            if (!wanderer.IsWanderer || !IsEligibleWanderer(wanderer))
                return;

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Checking rejoining for {wanderer.Name}")
                );
            }

            _partyManagement.AssignWandererToParty(wanderer, wanderer.Clan);
        }

        private void RemoveIneligibleWandererFromParty(Hero wanderer)
        {
            if (wanderer.PartyBelongedTo == null)
                return;

            if (wanderer.IsWanderer && IsEligibleWanderer(wanderer))
                return;

            var party = wanderer.PartyBelongedTo;

            if (party.IsActive)
            {
                party.MemberRoster.RemoveTroop(wanderer.CharacterObject);

                if (_settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"{wanderer.Name} removed from {party.Name}")
                    );
                }
            }

            RemoveFromClan(wanderer);
        }

        public void OnBeforeHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
        {
            if (victim == null || !victim.IsLord)
                return;

            var clan = victim.Clan;

            if (clan == null || clan == Clan.PlayerClan || clan.Leader != victim)
                return;

            bool hasOtherNobles = clan.Heroes.Any(h => victim != h && h.IsAlive && h.IsLord && !h.IsWanderer && !h.IsChild);

            if (hasOtherNobles)
                return;

            var wanderers = clan.Heroes.Where(h => h.IsWanderer && h.IsAlive).ToList();

            if (wanderers.Count == 0)
                return;

            if (_settings.SaveClan)
            {
                ElevateBestWandererToClanLeader(wanderers, clan);
            }
            else
            {
                foreach (var wanderer in wanderers)
                {
                    CleanupHeroRoles(wanderer);
                }
            }
        }

        private void ElevateBestWandererToClanLeader(System.Collections.Generic.List<Hero> wanderers, Clan clan)
        {
            var bestWanderer = wanderers.OrderByDescending(h => h.Level).First();

            // Clear CompanionOf before occupation change - same safety guard as PromoteWandererToNoble
            if (bestWanderer.CompanionOf != null)
                bestWanderer.CompanionOf = null;

            if (_settings.ChangeName)
            {
                bestWanderer.SetName(bestWanderer.FirstName, bestWanderer.FirstName);
            }

            bestWanderer.SetNewOccupation(Occupation.Lord);
            _equipmentService.GiveNobleKit(bestWanderer);
            clan.SetLeader(bestWanderer);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"{bestWanderer.Name} elevated to lead {clan.Name}")
                );
            }
        }

        // Helper methods
        private bool IsEligibleNoble(Hero hero)
        {
            if (hero.IsPregnant && !_settings.NoblesPartyPregnant)
                return false;

            if (hero.Age < _settings.NoblesPartyAge)
                return false;

            if (hero.IsFemale && _settings.NoblesPartyGender == 1)
                return false;

            if (!hero.IsFemale && _settings.NoblesPartyGender == 2)
                return false;

            return true;
        }

        private bool IsEligibleWanderer(Hero hero)
        {
            if (hero.IsPregnant && !_settings.PartyPregnant)
                return false;

            if (hero.Age < _settings.PartyAge)
                return false;

            if (hero.IsFemale && _settings.PartyGender == 1)
                return false;

            if (!hero.IsFemale && _settings.PartyGender == 2)
                return false;

            if (_settings.SameCulture && hero.Clan != null && hero.Culture != hero.Clan.Culture)
                return false;

            return true;
        }

        private void RemoveNobleFromParty(Hero noble)
        {
            var party = noble.PartyBelongedTo;

            if (party != null && party.IsActive)
            {
                party.MemberRoster.RemoveTroop(noble.CharacterObject);

                if (_settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"{noble.Name} removed from {party.Name}")
                    );
                }
            }
        }

        private void RemoveFromClan(Hero hero)
        {
            if (hero.CompanionOf != null)
            {
                hero.CompanionOf = null;
            }

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"{hero.Name} removed from clan {hero.Clan?.Name}")
                );
            }

            hero.Clan = null;
        }

        private void CleanupHeroRoles(Hero hero)
        {
            WanderersInPartiesBehavior.CleanupHeroRoles(hero);
        }

        private bool CanTransferHero(Hero hero)
        {
            if (hero.PartyBelongedTo == null)
                return true;

            return hero.PartyBelongedTo.MapEvent == null && hero.PartyBelongedTo.SiegeEvent == null;
        }

        private System.Collections.Generic.List<Hero> GetNoblesInParties(Clan clan)
        {
            return clan.Heroes
                .Where(h => h.IsActive 
                    && h.IsAlive 
                    && h.GovernorOf == null 
                    && !h.IsPartyLeader 
                    && h.PartyBelongedTo != null 
                    && h.PartyBelongedToAsPrisoner == null 
                    && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge 
                    && h.CharacterObject.Occupation == Occupation.Lord)
                .Where(h => _settings.NoblesPartyLeaveConsider * h.PartyBelongedTo.Party.PartySizeLimit <= h.PartyBelongedTo.MemberRoster.TotalManCount)
                .OrderByDescending(n => n.GetTraitLevel(DefaultTraits.Commander))
                .ToList();
        }

        private System.Collections.Generic.List<Hero> GetNoblesAvailableToLead(Clan clan)
        {
            return clan.Heroes
                .Where(h => h.IsActive 
                    && h.IsAlive 
                    && h.GovernorOf == null 
                    && h.PartyBelongedTo == null 
                    && h.PartyBelongedToAsPrisoner == null 
                    && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge 
                    && h.CharacterObject.Occupation == Occupation.Lord)
                .OrderByDescending(n => n.GetTraitLevel(DefaultTraits.Commander))
                .ToList();
        }

        private bool ShouldRemoveClanLeaderFromParty(int currentCount, int limit, Hero clanLeader)
        {
            return currentCount < limit && clanLeader != null && clanLeader.IsClanLeader;
        }

        private bool ShouldRemoveNoblesToFreePartySlots(int currentCount, int limit, System.Collections.Generic.List<Hero> noblesInParties, System.Collections.Generic.List<Hero> noblesCanLead)
        {
            if (currentCount >= limit || _settings.NoblesPartyLeave == 3)
                return false;

            if (_settings.NoblesPartyLeave == 1 && noblesCanLead.Any())
                return false;

            if (_settings.NoblesPartyLeave == 2)
            {
                if (noblesCanLead.Any())
                {
                    var bestInParty = noblesInParties.FirstOrDefault();
                    var bestCanLead = noblesCanLead.FirstOrDefault();

                    if (bestInParty != null && bestCanLead != null)
                    {
                        if (bestInParty.GetTraitLevel(DefaultTraits.Commander) <= bestCanLead.GetTraitLevel(DefaultTraits.Commander))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private void RemoveNoblesToFreeSlots(System.Collections.Generic.List<Hero> nobles, int limit, int currentCount)
        {
            int desired = limit - currentCount;
            int toRemove = Math.Min(nobles.Count, desired);
            var removeList = nobles.Take(toRemove).ToList();

            foreach (var noble in removeList)
            {
                if (MBRandom.RandomFloat < _settings.NoblesPartyLeaveChance)
                {
                    RemoveNobleFromParty(noble);
                }
            }
        }

        private void RemoveRandomNobles(System.Collections.Generic.List<Hero> nobles)
        {
            int toRemove = MBRandom.RandomInt(1, nobles.Count);
            var removeList = nobles.Take(toRemove).ToList();

            foreach (var noble in removeList)
            {
                if (MBRandom.RandomFloat < _settings.NoblesPartyLeaveChance)
                {
                    RemoveNobleFromParty(noble);
                }
            }
        }
    }
}