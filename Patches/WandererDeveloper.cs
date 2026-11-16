using System;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// Wanderer development applied to every newly created wanderer (see HeroCreatorPatch).
internal static class WandererDeveloper
{
#if !LOWER_THAN_1_5
    // 1.5.7: HeroDeveloper.CheckLevel(bool) became private.
    private static readonly MethodInfo? _checkLevelMethod = AccessTools.Method(typeof(HeroDeveloper), "CheckLevel", [typeof(bool)]);
    private static readonly Action<HeroDeveloper, bool>? _checkLevel =
        _checkLevelMethod != null ? AccessTools.MethodDelegate<Action<HeroDeveloper, bool>>(_checkLevelMethod) : null;
    private static bool _checkLevelMissingLogged;

    private static void CheckLevel(HeroDeveloper dev)
    {
        if (_checkLevel != null)
        {
            _checkLevel(dev, false);
            return;
        }
        if (_checkLevelMissingLogged) return;
        _checkLevelMissingLogged = true;
        WipLog.Error("HeroDeveloper.CheckLevel(bool) not found; wanderer levels are not rebuilt.");
    }
#endif

    internal static void Apply(Hero hero)
    {
        float ageFactor = ApplyAge(hero);
        AdjustSkills(hero, ageFactor);
        if (ModSettings.WandererAutoAttributes)
            RebuildDevelopment(hero);
        hero.HeroDeveloper.DevelopCharacterStats(); // picks perks for newly reached thresholds
    }

    // Fixed per-culture signature skill; applied as a weak third tier.
    private static SkillObject? CultureSkill(CultureObject? c) => c?.StringId switch
    {
        "khuzait"  => DefaultSkills.Riding,
        "battania" => DefaultSkills.Scouting,
        "sturgia"  => DefaultSkills.Athletics,
        "vlandia"  => DefaultSkills.Crossbow,
        "aserai"   => DefaultSkills.Trade,
        "empire"   => DefaultSkills.Steward,
        _ => null,
    };

    // Keeps vanilla age when inside range; returns 0.5..1 experience factor.
    private static float ApplyAge(Hero hero)
    {
        int minAge = ModSettings.WandererMinAge;
        int maxAge = ModSettings.WandererMaxAge;
        int min = MathF.Min(minAge, maxAge);
        int max = MathF.Max(minAge, maxAge);
        float age = hero.Age;
        if (age < min || age > max)
        {
            age = min + MBRandom.RandomFloat * (max - min);
            hero.SetBirthDay(CampaignTime.YearsFromNow(-age));
        }
        if (!ModSettings.WandererAgeScaling || max <= min) return 1f;
        return Balance.WandererDevelopment.MinAgeExperienceFactor
               + Balance.WandererDevelopment.AgeExperienceFactorRange * MBMath.ClampFloat((age - min) / (max - min), 0f, 1f);
    }

    private static void AdjustSkills(Hero hero, float ageFactor)
    {
        MBReadOnlyList<SkillObject> all = Skills.All;
        int n = all.Count;
        SkillObject[] sorted = new SkillObject[n];
        int[] values = new int[n];

        // Insertion sort, descending by template value.
        for (int i = 0; i < n; i++)
        {
            SkillObject sk = all[i];
            int v = hero.GetSkillValue(sk);
            int j = i;
            while (j > 0 && values[j - 1] < v)
            {
                values[j] = values[j - 1];
                sorted[j] = sorted[j - 1];
                j--;
            }
            values[j] = v;
            sorted[j] = sk;
        }

        // ±10% so duplicate templates aren't clones; older = slightly higher cap and one more competence.
        float jitter = MBRandom.RandomFloatRanged(Balance.WandererDevelopment.SkillJitterMin, Balance.WandererDevelopment.SkillJitterMax);
        float primary = ModSettings.WandererPrimarySkillBonus * Balance.WandererDevelopment.PercentToFraction * ageFactor * jitter;
        float secondary = ModSettings.WandererSecondarySkillBonus * Balance.WandererDevelopment.PercentToFraction * ageFactor * jitter;
        int cap = MathF.Round(ModSettings.WandererSkillCap
                              * (Balance.WandererDevelopment.SkillCapBaseFactor + Balance.WandererDevelopment.SkillCapAgeFactor * ageFactor));
        int secondaryCount = ageFactor >= Balance.WandererDevelopment.ExtraSecondaryAgeFactor
            ? Balance.WandererDevelopment.SecondaryCount + 1
            : Balance.WandererDevelopment.SecondaryCount;
        int limit = MathF.Min(n, Balance.WandererDevelopment.PrimaryCount + secondaryCount);
        HeroDeveloper dev = hero.HeroDeveloper;

        for (int i = 0; i < limit; i++)
        {
            if (values[i] <= 0) break;
            Raise(dev, hero, sorted[i], i < Balance.WandererDevelopment.PrimaryCount ? primary : secondary, cap);
        }

        SkillObject? cultureSkill = CultureSkill(hero.Culture);
        if (cultureSkill != null)
            Raise(dev, hero, cultureSkill, secondary * Balance.WandererDevelopment.CultureSkillBonusFactor, cap);

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"{hero.Name}: {sorted[0].Name} {values[0]}→{hero.GetSkillValue(sorted[0])}, {sorted[1].Name} {values[1]}→{hero.GetSkillValue(sorted[1])}, age {hero.Age:0}, cap {cap}");
    }

    private static void Raise(HeroDeveloper dev, Hero hero, SkillObject sk, float bonus, int cap)
    {
        int v = hero.GetSkillValue(sk);
        int nv = MathF.Min(cap, MathF.Round(v * (1f + bonus)));
        if (nv <= v) return;
        dev.SetInitialSkillLevel(sk, nv);
        dev.InitializeSkillXp(sk);
    }

    private static void RebuildDevelopment(Hero hero)
    {
        HeroDeveloper dev = hero.HeroDeveloper;
        CharacterDevelopmentModel model = Campaign.Current.Models.CharacterDevelopmentModel;
        MBReadOnlyList<SkillObject> skills = Skills.All;

        // Same formula as HeroDeveloper.SetInitialLevelFromSkills (private).
        float xp = Balance.WandererDevelopment.LevelXpOffset;
        for (int i = 0; i < skills.Count; i++)
            xp += Balance.WandererDevelopment.LevelXpSkillFactor
                  * MathF.Pow(hero.GetSkillValue(skills[i]), Balance.WandererDevelopment.LevelXpSkillExponent);
        int level = 1;
        while (level < Balance.WandererDevelopment.MaxLevel && model.SkillsRequiredForLevel(level + 1) <= xp) level++;
        hero.Level = 0;
        dev.SetInitialLevel(level);
#if LOWER_THAN_1_5
        dev.CheckLevel(false);
#else
        CheckLevel(dev);
#endif

        const int focusPoint = Balance.WandererDevelopment.SkillPerFocusPoint;
        const int attributePoint = Balance.WandererDevelopment.SkillPerAttributePoint;
        int maxFocus = model.MaxFocusPerSkill;
        int maxAttr = model.MaxAttribute;
        for (int i = 0; i < skills.Count; i++)
        {
            SkillObject sk = skills[i];
            int v = hero.GetSkillValue(sk);

            int focus = MathF.Min(maxFocus, (v + focusPoint - 1) / focusPoint);
            int curFocus = dev.GetFocus(sk);
            if (focus > curFocus) dev.AddFocus(sk, focus - curFocus, false);
            focus = MathF.Max(focus, curFocus);

            // Learning limit = (attr-1)*10 + focus*30; also ~1 attr per 40 skill for vanilla feel.
            int needAttr = MathF.Max(1 + v / Balance.WandererDevelopment.SkillPerVanillaAttribute,
                1 + (MathF.Max(0, v - focus * focusPoint) + attributePoint - 1) / attributePoint);
            needAttr = MBMath.ClampInt(needAttr, 1, maxAttr);
            CharacterAttribute[] attrs = sk.Attributes;
            for (int a = 0; a < attrs.Length; a++)
            {
                int cur = hero.GetAttributeValue(attrs[a]);
                if (cur < needAttr) dev.AddAttribute(attrs[a], needAttr - cur, false);
            }
        }
        dev.ClearUnspentPoints();
    }
}
