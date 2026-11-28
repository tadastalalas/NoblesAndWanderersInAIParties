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

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI clan wanderers buy and upgrade gear in settlements; troop kit on join; noble kit on promotion | gate: setting:BuyChancePerPiece > 0 and not setting:TroopKit / setting:UpgradeChancePerPiece > 0 / setting:TroopKit / always (noble kit, setting:NobleKitFullReplace) | buys and upgrades only usable gear, bows/crossbows with ammo, horses only for riders; kits replace the gear and pay half of the old gear's value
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
            // With the troop kit on, the kit is the wanderer's outfit: no random buys, only upgrades.
            if (ModSettings.BuyChancePerPiece > 0 && !ModSettings.TroopKit)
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
            EquipmentIndex equipmentSlot = (EquipmentIndex)slotIndex;
            if (!equipment[slotIndex].IsEmpty)
                continue;
            if (equipmentSlot == EquipmentIndex.HorseHarness && equipment[EquipmentIndex.Horse].IsEmpty)
                continue;
            if (MBRandom.RandomFloat >= ModSettings.BuyChancePerPiece)
                continue;

            EquipmentElement chosenItem = SelectItemToBuy(equipmentSlot, wanderer, settlement, equipment);
            if (chosenItem.IsEmpty)
                continue;

            if (GearRules.IsLauncher(chosenItem.Item))
                TryBuyLauncherWithAmmo(chosenItem, equipmentSlot, equipment, wanderer, settlement);
            else if (CanPurchaseItem(chosenItem, wanderer.Clan.Leader))
                PurchaseAndEquipItem(chosenItem, equipmentSlot, equipment, wanderer);
        }
    }

    private EquipmentElement SelectItemToBuy(EquipmentIndex slot, Hero wanderer, Settlement settlement, Equipment equipment)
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
            if (respectCulture && !GearRules.IsCultureMatch(item, heroCulture)) continue;
            if (!GearRules.CanUse(wanderer, item)) continue;
            if (rosterElement.EquipmentElement.ItemValue < minValue || rosterElement.EquipmentElement.ItemValue > maxValue) continue;
            if (!IsValidHorseIfNeeded(slot, item)) continue;
            if (GearRules.IsAmmo(item) && !GearRules.HasLauncherFor(equipment, item.ItemType)) continue;
            if (GearRules.IsLauncher(item) && !CanFitLauncherWithAmmo(item, slot, equipment, wanderer, settlement)) continue;

            candidates.Add(rosterElement.EquipmentElement);
        }

        return candidates.Count > 0
            ? candidates[MBRandom.RandomInt(candidates.Count)]
            : default;
    }

    // A bow / crossbow is only bought when enough free weapon slots and ammo are there to reach AmmoStacksPerLauncher.
    private bool CanFitLauncherWithAmmo(ItemObject launcher, EquipmentIndex slot, Equipment equipment, Hero wanderer, Settlement settlement)
    {
        ItemObject.ItemTypeEnum ammoType = GearRules.AmmoTypeFor(launcher);
        int needed = AmmoStacksNeeded(equipment, ammoType);
        if (needed == 0)
            return true;

        if (FreeWeaponSlots(equipment, slot).Count < needed)
            return false;

        return !FindAmmoToBuy(settlement, ammoType, needed, wanderer).IsEmpty;
    }

    private void TryBuyLauncherWithAmmo(EquipmentElement launcher, EquipmentIndex slot, Equipment equipment, Hero wanderer, Settlement settlement)
    {
        Hero leader = wanderer.Clan.Leader;
        ItemObject.ItemTypeEnum ammoType = GearRules.AmmoTypeFor(launcher.Item);
        int needed = AmmoStacksNeeded(equipment, ammoType);
        List<EquipmentIndex> freeSlots = FreeWeaponSlots(equipment, slot);
        EquipmentElement ammo = needed > 0 ? FindAmmoToBuy(settlement, ammoType, needed, wanderer) : default;
        if (needed > 0 && (ammo.IsEmpty || freeSlots.Count < needed))
            return;

        float totalCost = (launcher.ItemValue + needed * (ammo.IsEmpty ? 0 : ammo.ItemValue)) * ModSettings.ItemCostMultiplier;
        if (leader.Gold < totalCost)
            return;

        PurchaseAndEquipItem(launcher, slot, equipment, wanderer);
        for (int n = 0; n < needed; n++)
            PurchaseAndEquipItem(ammo, freeSlots[n], equipment, wanderer);
    }

    private static int AmmoStacksNeeded(Equipment equipment, ItemObject.ItemTypeEnum ammoType) =>
        Math.Max(0, Balance.Equipment.AmmoStacksPerLauncher - GearRules.CountAmmo(equipment, ammoType));

    private static List<EquipmentIndex> FreeWeaponSlots(Equipment equipment, EquipmentIndex except)
    {
        List<EquipmentIndex> free = [];
        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            if (i != except && equipment[i].IsEmpty)
                free.Add(i);
        }
        return free;
    }

    // Cheapest ammo of the type with enough stock; ammo ignores the min/max value band (it is always cheap).
    private static EquipmentElement FindAmmoToBuy(Settlement settlement, ItemObject.ItemTypeEnum ammoType, int amount, Hero wanderer)
    {
        bool respectCulture = ModSettings.RespectCulture;
        EquipmentElement best = default;
        foreach (ItemRosterElement rosterElement in settlement.ItemRoster)
        {
            if (rosterElement.Amount < amount) continue;
            ItemObject item = rosterElement.EquipmentElement.Item;
            if (item == null || item.ItemType != ammoType) continue;
            if (respectCulture && !GearRules.IsCultureMatch(item, wanderer.Culture)) continue;
            if (best.IsEmpty || rosterElement.EquipmentElement.ItemValue < best.ItemValue)
                best = rosterElement.EquipmentElement;
        }
        return best;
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
        bool mounted = GearRules.IsMounted(wanderer);

        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            if (!equipment[i].IsEmpty)
                continue;

            EquipmentIndex slot = (EquipmentIndex)i;

            if ((slot == EquipmentIndex.Horse || slot == EquipmentIndex.HorseHarness) && !mounted)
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
            if (respectCulture && !GearRules.IsCultureMatch(item, heroCulture)) continue;
            if (!GearRules.CanUse(wanderer, item)) continue;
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
        if (!GearRules.IsWeaponSlot(slot))
            return null;

        return item.Item.WeaponComponent?.PrimaryWeapon?.WeaponClass;
    }

    private bool MatchesWeaponClass(ItemObject item, EquipmentIndex slot, WeaponClass? desiredClass)
    {
        if (!GearRules.IsWeaponSlot(slot))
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

    // Full replacement of the battle gear; the replaced gear is sold and the gold goes to the clan leader who paid the hire.
    // payOldGear false = the old gear is dropped without a refund (free starting wanderers).
    public void GiveTroopKit(Hero wanderer, Clan clan, bool payOldGear = true)
    {
        if (WandererDresser.KeepsCreationKit(wanderer, clan))
        {
            if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} keeps the troop kit from creation (same culture as {clan.Name}).");
            return;
        }

        Equipment? kit = TroopKitBuilder.Build(wanderer, clan);
        if (kit == null)
            return;

        int soldValue = ReplaceEquipment(kit, wanderer.BattleEquipment, fullReplace: true);
        if (payOldGear)
            PayForOldGear(clan.Leader, soldValue);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Gave troop kit to {wanderer.Name}; old gear {(payOldGear ? "sold for " + soldValue + " to " + clan.Leader?.Name : "dropped")}");
    }

    public void GiveNobleKit(Hero newLord)
    {
        Hero? donor = FindNobleDonor(newLord);

        if (donor == null)
            return;

        int soldValue = ReplaceEquipment(donor.BattleEquipment, newLord.BattleEquipment, ModSettings.NobleKitFullReplace);
        PayForOldGear(newLord, soldValue);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Gave noble kit to {newLord.Name} (donor: {donor.Name}); old gear sold for {soldValue}");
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

    // fullReplace: slots empty in the source are emptied too; otherwise only filled source slots are copied.
    // Returns the value of the gear that was removed or replaced.
    internal static int ReplaceEquipment(Equipment source, Equipment target, bool fullReplace)
    {
        int removedValue = 0;
        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            EquipmentElement element = source[i];
            if (!fullReplace && element.IsEmpty)
                continue;

            EquipmentElement old = target[i];
            if (!old.IsEmpty && (old.Item != element.Item || old.ItemModifier != element.ItemModifier))
                removedValue += old.ItemValue;

            target.AddEquipmentToSlotWithoutAgent((EquipmentIndex)i, element);
        }
        return removedValue;
    }

    private static void PayForOldGear(Hero? receiver, int removedValue)
    {
        int gold = (int)(removedValue * Balance.Equipment.OldGearSaleRatio);
        if (receiver == null || gold <= 0)
            return;

        receiver.ChangeHeroGold(gold);
    }
}
