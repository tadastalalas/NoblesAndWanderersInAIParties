using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using MathF = TaleWorlds.Library.MathF;

namespace WanderersInParties.Services
{
    public class EquipmentService
    {
        private readonly MCMSettings _settings;

        public EquipmentService(MCMSettings settings)
        {
            _settings = settings;
        }

        public void TryUpgradeCompanionsInSettlement(Clan clan, Settlement settlement, MobileParty party)
        {
            if (party == null && !settlement.IsTown)
                return;

            var companions = clan.Heroes
                .Where(h => h.IsWanderer 
                    && h.CurrentSettlement == settlement 
                    && h.PartyBelongedTo == party)
                .ToList();

            foreach (var companion in companions)
            {
                if (_settings.BuyChancePerPiece > 0)
                {
                    TryBuyMissingEquipment(companion, settlement);
                }

                if (_settings.UpgradeChancePerPiece > 0)
                {
                    TryUpgradeEquipment(companion);
                }
            }
        }

        private void TryBuyMissingEquipment(Hero wanderer, Settlement settlement)
        {
            var equipment = wanderer.BattleEquipment;
            var emptySlots = FindEmptyEquipmentSlots(equipment, wanderer);

            if (emptySlots.Count == 0)
                return;

            if (MBRandom.RandomFloat >= _settings.BuyChancePerPiece)
                return;

            int slotIndex = emptySlots[MBRandom.RandomInt(emptySlots.Count)];
            var equipmentSlot = (EquipmentIndex)slotIndex;

            var chosenItem = SelectItemToBuy(equipmentSlot, wanderer, settlement);

            if (CanPurchaseItem(chosenItem, wanderer.Clan.Leader))
            {
                PurchaseAndEquipItem(chosenItem, equipmentSlot, equipment, wanderer);
            }
        }

        private List<int> FindEmptyEquipmentSlots(Equipment equipment, Hero wanderer)
        {
            var emptySlots = new List<int>();

            for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
            {
                if (!equipment[i].IsEmpty)
                    continue;

                var slot = (EquipmentIndex)i;

                // Skip horse harness if no mount
                if (slot == EquipmentIndex.HorseHarness && !wanderer.CharacterObject.HasMount())
                    continue;

                emptySlots.Add(i);
            }

            return emptySlots;
        }

        private EquipmentElement SelectItemToBuy(EquipmentIndex slot, Hero wanderer, Settlement settlement)
        {
            var leader = wanderer.Clan.Leader;
            int minValue = (int)(leader.Gold * _settings.MinValue);
            int maxValue = (int)(leader.Gold * _settings.MaxValue);
            bool respectCulture = _settings.RespectCulture;
            var heroCulture = wanderer.Culture;

            var candidates = new List<EquipmentElement>();
            foreach (var rosterElement in settlement.ItemRoster)
            {
                if (rosterElement.Amount <= 0) continue;
                var item = rosterElement.EquipmentElement.Item;
                if (item == null) continue;
                if (!Equipment.IsItemFitsToSlot(slot, item)) continue;
                if (respectCulture && item.Culture != heroCulture) continue;
                if (item.Value < minValue || item.Value > maxValue) continue;
                if (!IsValidHorseIfNeeded(slot, item)) continue;

                candidates.Add(new EquipmentElement(item));
            }

            return candidates.Count > 0
                ? candidates[MBRandom.RandomInt(candidates.Count)]
                : default;
        }

        private bool IsValidHorseIfNeeded(EquipmentIndex slot, ItemObject item)
        {
            if (slot != EquipmentIndex.Horse)
                return true;

            var horseComponent = item.HorseComponent;
            return horseComponent != null && horseComponent.IsMount;
        }

        private bool CanPurchaseItem(EquipmentElement item, Hero leader)
        {
            return !item.IsEmpty && leader.Gold >= (item.ItemValue * _settings.ItemCostMultiplier);
        }

        private void PurchaseAndEquipItem(EquipmentElement item, EquipmentIndex slot, Equipment equipment, Hero wanderer)
        {
            var leader = wanderer.Clan.Leader;
            leader.Gold -= (int)(item.ItemValue * _settings.ItemCostMultiplier);
            equipment.AddEquipmentToSlotWithoutAgent(slot, item);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Bought {item.Item.Name} for {wanderer.Name}")
                );
            }
        }

        private void TryUpgradeEquipment(Hero wanderer)
        {
            var equipment = wanderer.BattleEquipment;
            var filledSlots = FindFilledEquipmentSlots(equipment);

            if (filledSlots.Count == 0)
                return;

            if (MBRandom.RandomFloat >= _settings.UpgradeChancePerPiece)
                return;

            int slotIndex = filledSlots[MBRandom.RandomInt(filledSlots.Count)];
            var equipmentSlot = (EquipmentIndex)slotIndex;
            var oldItem = equipment[slotIndex];

            var betterItem = FindBetterEquipment(oldItem, equipmentSlot, wanderer);

            if (CanPurchaseItem(betterItem, wanderer.Clan.Leader))
            {
                PurchaseAndEquipUpgrade(betterItem, equipmentSlot, oldItem, equipment, wanderer);
            }
        }

        private List<int> FindFilledEquipmentSlots(Equipment equipment)
        {
            var filledSlots = new List<int>();

            for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
            {
                if (!equipment[i].IsEmpty)
                {
                    filledSlots.Add(i);
                }
            }

            return filledSlots;
        }

        private EquipmentElement FindBetterEquipment(EquipmentElement oldItem, EquipmentIndex slot, Hero wanderer)
        {
            var leader = wanderer.Clan.Leader;
            int minValue = (int)(leader.Gold * _settings.MinValue);
            int maxValue = (int)(leader.Gold * _settings.MaxValue);
            bool respectCulture = _settings.RespectCulture;
            var heroCulture = wanderer.Culture;
            var settlement = wanderer.CurrentSettlement;
            if (settlement == null)
                return default;

            WeaponClass? desiredWeaponClass = GetWeaponClass(oldItem, slot);
            int oldValue = oldItem.ItemValue;

            var candidates = new List<EquipmentElement>();
            foreach (var rosterElement in settlement.ItemRoster)
            {
                if (rosterElement.Amount <= 0) continue;
                var item = rosterElement.EquipmentElement.Item;
                if (item == null) continue;
                if (!Equipment.IsItemFitsToSlot(slot, item)) continue;
                if (respectCulture && item.Culture != heroCulture) continue;
                if (!IsValidHorseIfNeeded(slot, item)) continue;
                if (!MatchesWeaponClass(item, slot, desiredWeaponClass)) continue;
                if (item.Value <= oldValue || item.Value < minValue || item.Value > maxValue) continue;

                candidates.Add(new EquipmentElement(item));
            }

            if (candidates.Count == 0)
                return default;

            // Preserve previous behavior: random pick among qualifying upgrades.
            // (The earlier OrderBy was followed by a random index, so the order
            //  was effectively unused.)
            return candidates[MBRandom.RandomInt(candidates.Count)];
        }

        private WeaponClass? GetWeaponClass(EquipmentElement item, EquipmentIndex slot)
        {
            if (!IsWeaponSlot(slot))
                return null;

            return item.Item.WeaponComponent?.PrimaryWeapon?.WeaponClass;
        }

        private bool IsWeaponSlot(EquipmentIndex slot)
        {
            return slot == EquipmentIndex.Weapon0
                || slot == EquipmentIndex.Weapon1
                || slot == EquipmentIndex.Weapon2
                || slot == EquipmentIndex.Weapon3;
        }

        private bool MatchesWeaponClass(ItemObject item, EquipmentIndex slot, WeaponClass? desiredClass)
        {
            if (!IsWeaponSlot(slot))
                return true;

            var weaponClass = item.WeaponComponent?.PrimaryWeapon?.WeaponClass;
            return weaponClass.HasValue && desiredClass.HasValue && weaponClass.Value == desiredClass.Value;
        }

        private void PurchaseAndEquipUpgrade(EquipmentElement newItem, EquipmentIndex slot, EquipmentElement oldItem, Equipment equipment, Hero wanderer)
        {
            var leader = wanderer.Clan.Leader;
            leader.Gold -= (int)(newItem.ItemValue * _settings.ItemCostMultiplier);
            equipment.AddEquipmentToSlotWithoutAgent(slot, newItem);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Upgraded {oldItem.Item.Name} to {newItem.Item.Name} for {wanderer.Name}")
                );
            }
        }

        public void GiveTroopKit(Hero wanderer, Clan clan)
        {
            var donors = CharacterObject.All
                .Where(c => c.IsSoldier 
                    && c.Culture == clan.Culture 
                    && c.Tier == GetHeroTier(wanderer.CharacterObject))
                .ToList();

            if (donors.Count == 0)
                return;

            var donor = donors[MBRandom.RandomInt(donors.Count)];
            var sourceEquipments = donor.BattleEquipments.ToList();
            var sourceEquipment = sourceEquipments[MBRandom.RandomInt(sourceEquipments.Count)];

            CopyEquipment(sourceEquipment, wanderer.BattleEquipment);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Gave troop kit to {wanderer.Name} (donor: {donor.Name})")
                );
            }
        }

        public void GiveNobleKit(Hero newLord)
        {
            var donor = FindNobleDonor(newLord);

            if (donor == null)
                return;

            CopyEquipment(donor.BattleEquipment, newLord.BattleEquipment);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Gave noble kit to {newLord.Name} (donor: {donor.Name})")
                );
            }
        }

        private Hero? FindNobleDonor(Hero newLord)
        {
            bool IsEligibleDonor(Hero h) => h.IsLord && h != newLord && !h.IsChild;

            // Priority 1: Same clan, same gender
            var donors = newLord.Clan.Heroes
                .Where(IsEligibleDonor)
                .Where(h => h.IsFemale == newLord.IsFemale)
                .ToList();

            if (donors.Count > 0)
                return donors[MBRandom.RandomInt(donors.Count)];

            // Priority 2: Same clan, any gender
            donors = newLord.Clan.Heroes.Where(IsEligibleDonor).ToList();
            if (donors.Count > 0)
                return donors[MBRandom.RandomInt(donors.Count)];

            // Priority 3: Same kingdom, same gender
            if (newLord.Clan.Kingdom != null)
            {
                donors = newLord.Clan.Kingdom.Heroes
                    .Where(IsEligibleDonor)
                    .Where(h => h.IsFemale == newLord.IsFemale)
                    .ToList();

                if (donors.Count > 0)
                    return donors[MBRandom.RandomInt(donors.Count)];

                // Priority 4: Same kingdom, any gender
                donors = newLord.Clan.Kingdom.Heroes.Where(IsEligibleDonor).ToList();
                if (donors.Count > 0)
                    return donors[MBRandom.RandomInt(donors.Count)];
            }

            // Priority 5: Any alive lord
            donors = Hero.AllAliveHeroes.Where(IsEligibleDonor).ToList();
            return donors.Count > 0 ? donors[MBRandom.RandomInt(donors.Count)] : null;
        }

        private void CopyEquipment(Equipment source, Equipment target)
        {
            for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
            {
                var element = source[i];
                if (!element.IsEmpty)
                {
                    target.AddEquipmentToSlotWithoutAgent((EquipmentIndex)i, element);
                }
            }
        }

        private static int GetHeroTier(CharacterObject character)
        {
            return MathF.Min(
                MathF.Max(MathF.Ceiling(((float)character.Level - 5f) / 5f), 0),
                Campaign.Current.Models.CharacterStatsModel.MaxCharacterTier
            );
        }
    }
}