using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Troop kit on AI hire | gate: setting:TroopKit | always: picks a tier 3-5 troop outfit that fits the wanderer's best weapon skill and riding, with ammo.
internal static class TroopKitBuilder
{
    private sealed class Candidate
    {
        internal CharacterObject Donor = null!;
        internal Equipment Outfit = null!;
        internal bool HorseMatch;
        internal bool AllUsable;
        internal int TierDistance;
        internal int SkillSum;
        internal float Roll;
    }

    private sealed class Package
    {
        internal readonly List<EquipmentElement> Items = new();
        internal bool IsTop;
        internal int Value;
    }

    // Returns a full battle outfit (12 slots) or null when no troop fits.
    internal static Equipment? Build(Hero hero, Clan clan) => Build(hero, KitCulture(clan));

    // The culture whose troop tree a clan's kit comes from: the kingdom's, else the clan's own.
    internal static CultureObject? KitCulture(Clan clan) => clan.Kingdom?.Culture ?? clan.Culture;

    internal static Equipment? Build(Hero hero, CultureObject? culture)
    {
        SkillObject top = GetTopWeaponSkill(hero);
        bool mounted = GearRules.IsMounted(hero);
        int targetTier = GetTargetTier(hero);

        List<List<CharacterObject>> pools = BuildPools(culture);

        Candidate? best = null;
        foreach (List<CharacterObject> pool in pools)
        {
            best = PickBest(hero, pool, top, mounted, targetTier, requireTop: true);
            if (best != null) break;
        }

        if (best == null && pools.Count > 0)
            best = PickBest(hero, pools[0], top, mounted, targetTier, requireTop: false);
        if (best == null)
            best = PickBest(hero, pools.SelectMany(p => p).ToList(), top, mounted, targetTier, requireTop: false);
        if (best == null)
        {
            if (WipLog.IsDebugEnabled)
                WipLog.Debug($"[TroopKit] No tier {Balance.Equipment.MinKitTier}-{Balance.Equipment.MaxKitTier} troop found for {hero.Name}; gear kept.");
            return null;
        }

        Equipment kit = Assemble(hero, best, top, mounted);

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"[TroopKit] {hero.Name} (lvl {hero.Level}, top {top.StringId}, mounted {mounted}) -> {best.Donor.StringId} (tier {best.Donor.Tier}, culture {best.Donor.Culture?.StringId}).");

        return kit;
    }

    internal static SkillObject GetTopWeaponSkill(Hero hero)
    {
        SkillObject top = DefaultSkills.OneHanded;
        top = Higher(hero, top, DefaultSkills.TwoHanded);
        top = Higher(hero, top, DefaultSkills.Polearm);
        top = Higher(hero, top, DefaultSkills.Bow);
        top = Higher(hero, top, DefaultSkills.Crossbow);
        return Higher(hero, top, DefaultSkills.Throwing);
    }

    // Read from the running campaign on every call: each campaign creates its own SkillObjects (Game.InitializeDefaultGameObjects),
    // so a cached set from an earlier campaign in the same game session reads 0 for every hero. Ties keep the earlier skill.
    private static SkillObject Higher(Hero hero, SkillObject current, SkillObject candidate) =>
        hero.GetSkillValue(candidate) > hero.GetSkillValue(current) ? candidate : current;

    private static int GetTargetTier(Hero hero)
    {
        int tier = (int)Math.Ceiling((hero.Level - Balance.Equipment.TierLevelOffset) / Balance.Equipment.LevelsPerTier);
        return MBMath.ClampInt(tier, Balance.Equipment.MinKitTier, Balance.Equipment.MaxKitTier);
    }

    // Pools in priority order: kingdom culture tree, its tavern mercenaries, other tavern mercenaries,
    // minor factions of the culture, other minor factions. Bandits never.
    private static List<List<CharacterObject>> BuildPools(CultureObject? culture)
    {
        var seen = new HashSet<CharacterObject>();
        var pools = new List<List<CharacterObject>>();

        var cultures = MBObjectManager.Instance.GetObjectTypeList<CultureObject>()
            .Where(c => c != null && !c.IsBandit)
            .ToList();

        if (culture != null)
            pools.Add(Collect(seen, new[] { culture.BasicTroop, culture.EliteBasicTroop }));

        if (culture != null)
            pools.Add(Collect(seen, culture.BasicMercenaryTroops ?? Enumerable.Empty<CharacterObject>()));

        pools.Add(Collect(seen, cultures
            .Where(c => c != culture)
            .SelectMany(c => c.BasicMercenaryTroops ?? Enumerable.Empty<CharacterObject>())));

        var minorClans = Clan.All
            .Where(c => c != null && c.IsMinorFaction && !c.IsBanditFaction && !c.IsEliminated
                        && c.BasicTroop != null && c.BasicTroop != c.Culture?.BasicTroop)
            .ToList();

        pools.Add(Collect(seen, minorClans.Where(c => c.Culture == culture).Select(c => c.BasicTroop)));
        pools.Add(Collect(seen, minorClans.Where(c => c.Culture != culture).Select(c => c.BasicTroop)));

        pools.RemoveAll(p => p.Count == 0);
        return pools;
    }

    // Walks the upgrade trees from the roots and keeps the tier MinKitTier..MaxKitTier soldiers.
    private static List<CharacterObject> Collect(HashSet<CharacterObject> seen, IEnumerable<CharacterObject?> roots)
    {
        var result = new List<CharacterObject>();
        var stack = new Stack<CharacterObject>();
        foreach (CharacterObject? root in roots)
            if (root != null) stack.Push(root);

        while (stack.Count > 0)
        {
            CharacterObject troop = stack.Pop();
            if (troop.IsHero || !seen.Add(troop)) continue;

            if (troop.Tier >= Balance.Equipment.MinKitTier && troop.Tier <= Balance.Equipment.MaxKitTier
                && troop.Culture != null && !troop.Culture.IsBandit)
                result.Add(troop);

            CharacterObject[]? targets = troop.UpgradeTargets;
            if (targets == null) continue;
            foreach (CharacterObject next in targets)
                if (next != null) stack.Push(next);
        }
        return result;
    }

    private static Candidate? PickBest(Hero hero, List<CharacterObject> pool, SkillObject top, bool mounted, int targetTier, bool requireTop)
    {
        Candidate? best = null;
        foreach (CharacterObject donor in pool)
        {
            IEnumerable<Equipment>? outfits = donor.BattleEquipments;
            if (outfits == null) continue;

            foreach (Equipment outfit in outfits)
            {
                if (outfit == null) continue;
                if (requireTop && !HasUsableTopWeapon(hero, outfit, top)) continue;
                if (!requireTop && !HasAnyWeapon(outfit)) continue;

                ItemObject? horse = outfit[EquipmentIndex.Horse].Item;
                bool hasUsableHorse = horse != null && GearRules.CanUse(hero, horse);

                var c = new Candidate
                {
                    Donor = donor,
                    Outfit = outfit,
                    HorseMatch = mounted ? hasUsableHorse : horse == null,
                    AllUsable = AllUsable(hero, outfit),
                    TierDistance = Math.Abs(donor.Tier - targetTier),
                    SkillSum = WeaponSkillSum(hero, outfit),
                    Roll = MBRandom.RandomFloat
                };

                if (best == null || IsBetter(c, best)) best = c;
            }
        }
        return best;
    }

    private static bool IsBetter(Candidate a, Candidate b)
    {
        if (a.HorseMatch != b.HorseMatch) return a.HorseMatch;
        if (a.AllUsable != b.AllUsable) return a.AllUsable;
        if (a.TierDistance != b.TierDistance) return a.TierDistance < b.TierDistance;
        if (a.SkillSum != b.SkillSum) return a.SkillSum > b.SkillSum;
        return a.Roll > b.Roll;
    }

    private static bool HasUsableTopWeapon(Hero hero, Equipment outfit, SkillObject top)
    {
        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            ItemObject? item = outfit[i].Item;
            if (item == null || GearRules.IsAmmo(item) || GearRules.IsShield(item)) continue;
            if (item.RelevantSkill == top && GearRules.CanUse(hero, item)) return true;
        }
        return false;
    }

    private static bool HasAnyWeapon(Equipment outfit)
    {
        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            ItemObject? item = outfit[i].Item;
            if (item != null && !GearRules.IsAmmo(item) && !GearRules.IsShield(item)) return true;
        }
        return false;
    }

    private static bool AllUsable(Hero hero, Equipment outfit)
    {
        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
        {
            ItemObject? item = outfit[i].Item;
            if (item != null && !GearRules.CanUse(hero, item)) return false;
        }
        return true;
    }

    private static int WeaponSkillSum(Hero hero, Equipment outfit)
    {
        var skills = new HashSet<SkillObject>();
        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            ItemObject? item = outfit[i].Item;
            if (item?.RelevantSkill != null && !GearRules.IsAmmo(item)) skills.Add(item.RelevantSkill);
        }
        int sum = 0;
        foreach (SkillObject s in skills) sum += hero.GetSkillValue(s);
        return sum;
    }

    private static Equipment Assemble(Hero hero, Candidate pick, SkillObject top, bool mounted)
    {
        var kit = new Equipment();
        Equipment outfit = pick.Outfit;

        List<Package> packages = BuildPackages(hero, pick.Donor, outfit, top);
        int slot = (int)EquipmentIndex.Weapon0;
        int slotEnd = (int)EquipmentIndex.NumPrimaryWeaponSlots;
        foreach (Package p in packages.OrderByDescending(p => p.IsTop).ThenByDescending(p => p.Value))
        {
            if (slot + p.Items.Count > slotEnd) continue;
            foreach (EquipmentElement e in p.Items)
                kit[slot++] = e;
        }

        kit[EquipmentIndex.ExtraWeaponSlot] = outfit[EquipmentIndex.ExtraWeaponSlot];
        for (EquipmentIndex i = EquipmentIndex.Head; i <= EquipmentIndex.Cape; i++)
            kit[i] = outfit[i];

        ItemObject? horse = outfit[EquipmentIndex.Horse].Item;
        if (mounted && horse != null && GearRules.CanUse(hero, horse))
        {
            kit[EquipmentIndex.Horse] = outfit[EquipmentIndex.Horse];
            kit[EquipmentIndex.HorseHarness] = outfit[EquipmentIndex.HorseHarness];
        }

        return kit;
    }

    private static List<Package> BuildPackages(Hero hero, CharacterObject donor, Equipment outfit, SkillObject top)
    {
        var packages = new List<Package>();
        var ammo = new List<EquipmentElement>();
        var weapons = new List<EquipmentElement>();

        for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
        {
            EquipmentElement e = outfit[i];
            if (e.Item == null) continue;
            if (GearRules.IsAmmo(e.Item)) ammo.Add(e);
            else weapons.Add(e);
        }

        bool thrownAdded = false;
        foreach (EquipmentElement w in weapons)
        {
            ItemObject item = w.Item;
            if (!GearRules.CanUse(hero, item)) continue;

            var p = new Package { IsTop = item.RelevantSkill == top, Value = GearRules.SkillFor(hero, item) };

            if (GearRules.IsLauncher(item))
            {
                EquipmentElement? ammoItem = FindAmmo(donor, ammo, GearRules.AmmoTypeFor(item));
                if (ammoItem == null) continue;
                p.Items.Add(w);
                for (int n = 0; n < Balance.Equipment.AmmoStacksPerLauncher; n++)
                    p.Items.Add(ammoItem.Value);
            }
            else if (GearRules.IsThrown(item) && top == DefaultSkills.Throwing)
            {
                if (thrownAdded) continue;
                thrownAdded = true;
                for (int n = 0; n < Balance.Equipment.ThrownStacksWhenMain; n++)
                    p.Items.Add(w);
            }
            else
            {
                p.Items.Add(w);
            }

            packages.Add(p);
        }
        return packages;
    }

    // Ammo for a launcher: from the outfit first, then from the donor's other battle outfits.
    private static EquipmentElement? FindAmmo(CharacterObject donor, List<EquipmentElement> outfitAmmo, ItemObject.ItemTypeEnum ammoType)
    {
        foreach (EquipmentElement a in outfitAmmo)
            if (a.Item.ItemType == ammoType) return a;

        IEnumerable<Equipment>? outfits = donor.BattleEquipments;
        if (outfits == null) return null;
        foreach (Equipment o in outfits)
        {
            if (o == null) continue;
            for (EquipmentIndex i = EquipmentIndex.Weapon0; i < EquipmentIndex.NumPrimaryWeaponSlots; i++)
            {
                ItemObject? item = o[i].Item;
                if (item != null && item.ItemType == ammoType) return o[i];
            }
        }
        return null;
    }
}
