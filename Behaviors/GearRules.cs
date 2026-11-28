using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;

namespace WanderersInParties.Behaviors;

// Shared item rules for the troop kit and for AI wanderers buying / upgrading gear.
internal static class GearRules
{
    internal static bool IsMounted(Hero hero) =>
        hero.GetSkillValue(DefaultSkills.Riding) > hero.GetSkillValue(DefaultSkills.Athletics);

    // Bow, crossbow (and sling / guns): an item whose ammo is a different item type.
    internal static bool IsLauncher(ItemObject item)
    {
        ItemObject.ItemTypeEnum ammo = ItemObject.GetAmmoTypeForItemType(item.ItemType);
        return ammo != ItemObject.ItemTypeEnum.Invalid && ammo != item.ItemType;
    }

    internal static ItemObject.ItemTypeEnum AmmoTypeFor(ItemObject launcher) =>
        ItemObject.GetAmmoTypeForItemType(launcher.ItemType);

    internal static bool IsAmmo(ItemObject item) =>
        item.ItemType == ItemObject.ItemTypeEnum.Arrows
        || item.ItemType == ItemObject.ItemTypeEnum.Bolts
        || item.ItemType == ItemObject.ItemTypeEnum.SlingStones
        || item.ItemType == ItemObject.ItemTypeEnum.Bullets;

    internal static bool IsThrown(ItemObject item) => item.ItemType == ItemObject.ItemTypeEnum.Thrown;

    internal static bool IsShield(ItemObject item) => item.ItemType == ItemObject.ItemTypeEnum.Shield;

    internal static int SkillFor(Hero hero, ItemObject item)
    {
        SkillObject? skill = item.RelevantSkill;
        return skill != null ? hero.GetSkillValue(skill) : 0;
    }

    // The hero's skill meets the item's difficulty (bows, crossbows, horses, …). Items without a skill always fit.
    internal static bool CanUse(Hero hero, ItemObject item)
    {
        SkillObject? skill = item.RelevantSkill;
        return skill == null || item.Difficulty <= hero.GetSkillValue(skill);
    }

    // Items without a culture or of the neutral culture fit every culture.
    internal static bool IsCultureMatch(ItemObject item, CultureObject culture) =>
        item.Culture == null || item.Culture.StringId == CampaignData.CultureNeutral || item.Culture == culture;

    internal static bool IsWeaponSlot(EquipmentIndex slot) =>
        slot >= EquipmentIndex.Weapon0 && slot < EquipmentIndex.NumPrimaryWeaponSlots;

    internal static int CountAmmo(Equipment equipment, ItemObject.ItemTypeEnum ammoType)
    {
        int count = 0;
        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            ItemObject? item = equipment[i].Item;
            if (item != null && item.ItemType == ammoType) count++;
        }
        return count;
    }

    internal static bool HasLauncherFor(Equipment equipment, ItemObject.ItemTypeEnum ammoType)
    {
        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            ItemObject? item = equipment[i].Item;
            if (item != null && IsLauncher(item) && AmmoTypeFor(item) == ammoType) return true;
        }
        return false;
    }
}
