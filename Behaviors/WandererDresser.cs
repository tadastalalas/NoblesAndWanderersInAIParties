using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Dress new wanderers | gate: setting:DressNewWanderers | always: gives every new tavern wanderer the troop kit of its own culture at creation
internal static class WandererDresser
{
    // Only clanless adult wanderers from templates with a tavern backstory; quest and story heroes keep their gear.
    internal static bool ShouldDress(CharacterObject template, Hero hero, Clan? faction)
    {
        return faction == null
            && template.Occupation == Occupation.Wanderer
            && hero.Age >= Campaign.Current.Models.AgeModel.HeroComesOfAge
            && GameTexts.TryGetText(VanillaIds.PreBackstoryText, out _, template.StringId);
    }

    // Battle gear only; the civilian clothes stay from the template. No gold changes hands.
    internal static void Dress(Hero hero)
    {
        Equipment? kit = TroopKitBuilder.Build(hero, hero.Culture);
        if (kit == null)
            return;

        EquipmentService.ReplaceEquipment(kit, hero.BattleEquipment, fullReplace: true);
        ApplyCompanionModifiers(hero.BattleEquipment);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Dressed new wanderer {hero.Name} in a {hero.Culture?.StringId} troop kit.");
    }

    // A wanderer dressed at creation keeps that kit when hired by a clan whose kit culture is the wanderer's own.
    internal static bool KeepsCreationKit(Hero hero, Clan clan)
    {
        CultureObject? kitCulture = TroopKitBuilder.KitCulture(clan);
        return kitCulture != null && hero.Culture == kitCulture && !WearsTemplateGear(hero);
    }

    // Unhired wanderers never buy gear, so gear that differs from every battle set of the template means it was dressed.
    private static bool WearsTemplateGear(Hero hero)
    {
        CharacterObject? template = hero.Template;
        if (template == null)
            return true;

        var sets = template.BattleEquipments.Where(e => e != null && !e.IsEmpty()).ToList();
        if (sets.Count == 0)
            return true;

        Equipment current = hero.BattleEquipment;
        return sets.Any(set => SameItems(set, current));
    }

    private static bool SameItems(Equipment a, Equipment b)
    {
        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            if (a[i].Item != b[i].Item)
                return false;
        }
        return true;
    }

    // Same quality modifiers vanilla gives new companions, for creators (other mods) that skip AdjustEquipments.
    private static void ApplyCompanionModifiers(Equipment equipment)
    {
        ItemModifier? armor = MBObjectManager.Instance.GetObject<ItemModifier>(VanillaIds.CompanionArmorModifier);
        ItemModifier? weapon = MBObjectManager.Instance.GetObject<ItemModifier>(VanillaIds.CompanionWeaponModifier);
        ItemModifier? horse = MBObjectManager.Instance.GetObject<ItemModifier>(VanillaIds.CompanionHorseModifier);

        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            ItemObject? item = equipment[i].Item;
            if (item == null)
                continue;

            ItemModifier? modifier = item.ArmorComponent != null ? armor
                : item.HorseComponent != null ? horse
                : item.WeaponComponent != null ? weapon
                : null;
            if (modifier != null)
                equipment[i] = new EquipmentElement(item, modifier);
        }
    }
}
