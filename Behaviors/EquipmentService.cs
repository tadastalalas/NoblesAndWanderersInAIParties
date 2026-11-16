using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;
using MathF = TaleWorlds.Library.MathF;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI clan wanderers buy and upgrade gear in settlements; troop kit on join; noble kit on promotion | gate: setting:BuyChancePerPiece > 0 / setting:UpgradeChancePerPiece > 0 / setting:TroopKit / always (noble kit)
internal class EquipmentService
{
    private const int SameClanFlag = 4;
    private const int SameKingdomFlag = 2;
    private const int SameGenderFlag = 1;

    public void TryUpgradeCompanionsInSettlement(Clan clan, Settlement settlement, MobileParty party)
    {
        if (clan?.Leader == null)
            return;

        if (party == null && !settlement.IsTown)
            return;

        List<Hero> companions = [];
        MBReadOnlyList<Hero> clanCompanions = clan.Companions;
        for (int i = 0; i < clanCompanions.Count; i++)
        {
            Hero h = clanCompanions[i];
            if (h.IsWanderer && h.CurrentSettlement == settlement && h.PartyBelongedTo == party)
                companions.Add(h);
        }

        for (int i = 0; i < companions.Count; i++)
        {
            Hero companion = companions[i];
            if (ModSettings.BuyChancePerPiece > 0)
                TryBuyMissingEquipment(companion, settlement);

            if (ModSettings.UpgradeChancePerPiece > 0)
                TryUpgradeEquipment(companion);
        }
    }

    private void TryBuyMissingEquipment(Hero wanderer, Settlement settlement)
    {
        Equipment equipment = wanderer.BattleEquipment;
        List<int> emptySlots = FindEmptyEquipmentSlots(equipment, wanderer);

        for (int i = 0; i < emptySlots.Count; i++)
        {
            int slotIndex = emptySlots[i];
            if (MBRandom.RandomFloat >= ModSettings.BuyChancePerPiece)
                continue;

            EquipmentIndex equipmentSlot = (EquipmentIndex)slotIndex;
            EquipmentElement chosenItem = SelectItemToBuy(equipmentSlot, wanderer, settlement);

            if (CanPurchaseItem(chosenItem, wanderer.Clan.Leader))
                PurchaseAndEquipItem(chosenItem, equipmentSlot, equipment, wanderer);
        }
    }

    private EquipmentElement SelectItemToBuy(EquipmentIndex slot, Hero wanderer, Settlement settlement)
    {
        Hero leader = wanderer.Clan.Leader;
        int minValue = (int)(leader.Gold * ModSettings.MinValue);
        int maxValue = (int)(leader.Gold * ModSettings.MaxValue);
        bool respectCulture = ModSettings.RespectCulture;
        CultureObject heroCulture = wanderer.Culture;

        List<EquipmentElement> candidates = [];
        foreach (ItemRosterElement rosterElement in settlement.ItemRoster)
        {
            if (rosterElement.Amount <= 0) continue;
            ItemObject item = rosterElement.EquipmentElement.Item;
            if (item == null) continue;
            if (!Equipment.IsItemFitsToSlot(slot, item)) continue;
            if (respectCulture && item.Culture != heroCulture) continue;
            if (rosterElement.EquipmentElement.ItemValue < minValue || rosterElement.EquipmentElement.ItemValue > maxValue) continue;
            if (!IsValidHorseIfNeeded(slot, item)) continue;

            candidates.Add(rosterElement.EquipmentElement);
        }

        return candidates.Count > 0
            ? candidates[MBRandom.RandomInt(candidates.Count)]
            : default;
    }

    private bool IsValidHorseIfNeeded(EquipmentIndex slot, ItemObject item)
    {
        if (slot != EquipmentIndex.Horse)
            return true;

        HorseComponent horseComponent = item.HorseComponent;
        return horseComponent != null && horseComponent.IsMount;
    }

    private List<int> FindEmptyEquipmentSlots(Equipment equipment, Hero wanderer)
    {
        List<int> emptySlots = [];

        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            if (!equipment[i].IsEmpty)
                continue;

            EquipmentIndex slot = (EquipmentIndex)i;

            if (slot == EquipmentIndex.HorseHarness && !wanderer.CharacterObject.HasMount())
                continue;

            emptySlots.Add(i);
        }

        return emptySlots;
    }

    private bool CanPurchaseItem(EquipmentElement item, Hero leader) =>
        !item.IsEmpty && leader.Gold >= (item.ItemValue * ModSettings.ItemCostMultiplier);

    private void PurchaseAndEquipItem(EquipmentElement item, EquipmentIndex slot, Equipment equipment, Hero wanderer)
    {
        Hero leader = wanderer.Clan.Leader;
        leader.Gold -= (int)(item.ItemValue * ModSettings.ItemCostMultiplier);
        wanderer.CurrentSettlement?.ItemRoster.AddToCounts(item, -1);
        equipment.AddEquipmentToSlotWithoutAgent(slot, item);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Bought {item.Item.Name} for {wanderer.Name}");
    }

    private void TryUpgradeEquipment(Hero wanderer)
    {
        Equipment equipment = wanderer.BattleEquipment;
        List<int> filledSlots = FindFilledEquipmentSlots(equipment);

        for (int i = 0; i < filledSlots.Count; i++)
        {
            int slotIndex = filledSlots[i];
            if (MBRandom.RandomFloat >= ModSettings.UpgradeChancePerPiece)
                continue;

            EquipmentIndex equipmentSlot = (EquipmentIndex)slotIndex;
            EquipmentElement oldItem = equipment[slotIndex];
            EquipmentElement betterItem = FindBetterEquipment(oldItem, equipmentSlot, wanderer);

            if (CanPurchaseItem(betterItem, wanderer.Clan.Leader))
                PurchaseAndEquipUpgrade(betterItem, equipmentSlot, oldItem, equipment, wanderer);
        }
    }

    private List<int> FindFilledEquipmentSlots(Equipment equipment)
    {
        List<int> filledSlots = [];

        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            if (!equipment[i].IsEmpty)
                filledSlots.Add(i);
        }

        return filledSlots;
    }

    private EquipmentElement FindBetterEquipment(EquipmentElement oldItem, EquipmentIndex slot, Hero wanderer)
    {
        Hero leader = wanderer.Clan.Leader;
        int minValue = (int)(leader.Gold * ModSettings.MinValue);
        int maxValue = (int)(leader.Gold * ModSettings.MaxValue);
        bool respectCulture = ModSettings.RespectCulture;
        CultureObject heroCulture = wanderer.Culture;
        Settlement settlement = wanderer.CurrentSettlement;
        if (settlement == null)
            return default;

        WeaponClass? desiredWeaponClass = GetWeaponClass(oldItem, slot);
        int oldValue = oldItem.ItemValue;

        List<EquipmentElement> candidates = [];
        foreach (ItemRosterElement rosterElement in settlement.ItemRoster)
        {
            if (rosterElement.Amount <= 0) continue;
            ItemObject item = rosterElement.EquipmentElement.Item;
            if (item == null) continue;
            if (!Equipment.IsItemFitsToSlot(slot, item)) continue;
            if (respectCulture && item.Culture != heroCulture) continue;
            if (!IsValidHorseIfNeeded(slot, item)) continue;
            if (!MatchesWeaponClass(item, slot, desiredWeaponClass)) continue;
            if (rosterElement.EquipmentElement.ItemValue <= oldValue || rosterElement.EquipmentElement.ItemValue < minValue || rosterElement.EquipmentElement.ItemValue > maxValue) continue;

            candidates.Add(rosterElement.EquipmentElement);
        }

        if (candidates.Count == 0)
            return default;

        return candidates[MBRandom.RandomInt(candidates.Count)];
    }

    private WeaponClass? GetWeaponClass(EquipmentElement item, EquipmentIndex slot)
    {
        if (!IsWeaponSlot(slot))
            return null;

        return item.Item.WeaponComponent?.PrimaryWeapon?.WeaponClass;
    }

    private bool IsWeaponSlot(EquipmentIndex slot) =>
        slot == EquipmentIndex.Weapon0
        || slot == EquipmentIndex.Weapon1
        || slot == EquipmentIndex.Weapon2
        || slot == EquipmentIndex.Weapon3;

    private bool MatchesWeaponClass(ItemObject item, EquipmentIndex slot, WeaponClass? desiredClass)
    {
        if (!IsWeaponSlot(slot))
            return true;

        WeaponClass? weaponClass = item.WeaponComponent?.PrimaryWeapon?.WeaponClass;
        return weaponClass.HasValue && desiredClass.HasValue && weaponClass.Value == desiredClass.Value;
    }

    private void PurchaseAndEquipUpgrade(EquipmentElement newItem, EquipmentIndex slot, EquipmentElement oldItem, Equipment equipment, Hero wanderer)
    {
        Hero leader = wanderer.Clan.Leader;
        leader.Gold -= (int)(newItem.ItemValue * ModSettings.ItemCostMultiplier);
        wanderer.CurrentSettlement?.ItemRoster.AddToCounts(newItem, -1);
        equipment.AddEquipmentToSlotWithoutAgent(slot, newItem);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Upgraded {oldItem.Item.Name} to {newItem.Item.Name} for {wanderer.Name}");
    }

    public void GiveTroopKit(Hero wanderer, Clan clan)
    {
        int heroTier = GetHeroTier(wanderer.CharacterObject);
        List<CharacterObject> donors = [];
        foreach (CharacterObject c in CharacterObject.All)
        {
            if (c.IsSoldier && c.Culture == clan.Culture && c.Tier == heroTier)
                donors.Add(c);
        }

        if (donors.Count == 0)
            return;

        CharacterObject donor = donors[MBRandom.RandomInt(donors.Count)];
        List<Equipment> sourceEquipments = new(donor.BattleEquipments);
        if (sourceEquipments.Count == 0)
            return;
        Equipment sourceEquipment = sourceEquipments[MBRandom.RandomInt(sourceEquipments.Count)];

        CopyEquipment(sourceEquipment, wanderer.BattleEquipment);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Gave troop kit to {wanderer.Name} (donor: {donor.Name})");
    }

    public void GiveNobleKit(Hero newLord)
    {
        Hero? donor = FindNobleDonor(newLord);

        if (donor == null)
            return;

        CopyEquipment(donor.BattleEquipment, newLord.BattleEquipment);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Gave noble kit to {newLord.Name} (donor: {donor.Name})");
    }

    // Eligible lords from the clan, then the kingdom, then everyone (first occurrence kept), ranked
    // same clan > same kingdom > same gender (ties keep that order); one of the top NobleDonorTopCount at random.
    private Hero? FindNobleDonor(Hero newLord)
    {
        List<Hero> pool = [];
        HashSet<Hero> seen = [];
        AddEligibleDonors(newLord.Clan.Heroes, newLord, pool, seen);
        if (newLord.Clan.Kingdom != null)
            AddEligibleDonors(newLord.Clan.Kingdom.Heroes, newLord, pool, seen);
        AddEligibleDonors(Hero.AllAliveHeroes, newLord, pool, seen);

        if (pool.Count == 0)
            return null;

        List<int> ranks = new(pool.Count);
        int topRank = 0;
        for (int i = 0; i < pool.Count; i++)
        {
            int rank = DonorRank(pool[i], newLord);
            ranks.Add(rank);
            if (rank > topRank) topRank = rank;
        }

        int pick = MBRandom.RandomInt(Math.Min(pool.Count, Balance.Equipment.NobleDonorTopCount));
        for (int rank = topRank; rank >= 0; rank--)
        {
            for (int i = 0; i < pool.Count; i++)
            {
                if (ranks[i] != rank) continue;
                if (pick == 0) return pool[i];
                pick--;
            }
        }
        return null;
    }

    private static void AddEligibleDonors(IEnumerable<Hero> heroes, Hero newLord, List<Hero> pool, HashSet<Hero> seen)
    {
        foreach (Hero h in heroes)
        {
            if (h.IsLord && h != newLord && !h.IsChild && seen.Add(h))
                pool.Add(h);
        }
    }

    // Bit flags so a higher number = better match: same clan beats same kingdom beats same gender.
    private static int DonorRank(Hero h, Hero newLord)
    {
        int rank = 0;
        if (h.Clan == newLord.Clan) rank |= SameClanFlag;
        if (h.Clan?.Kingdom != null && h.Clan.Kingdom == newLord.Clan.Kingdom) rank |= SameKingdomFlag;
        if (h.IsFemale == newLord.IsFemale) rank |= SameGenderFlag;
        return rank;
    }

    private void CopyEquipment(Equipment source, Equipment target)
    {
        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            EquipmentElement element = source[i];
            if (!element.IsEmpty)
                target.AddEquipmentToSlotWithoutAgent((EquipmentIndex)i, element);
        }
    }

    private static int GetHeroTier(CharacterObject character) =>
        MathF.Min(
            MathF.Max(MathF.Ceiling(((float)character.Level - Balance.Equipment.TierLevelOffset) / Balance.Equipment.LevelsPerTier), 0),
            Campaign.Current.Models.CharacterStatsModel.MaxCharacterTier);
}
