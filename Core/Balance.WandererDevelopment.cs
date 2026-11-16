namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class WandererDevelopment
    {
        // Best template skills raised by the primary bonus, next ones by the secondary bonus.
        internal const int PrimaryCount = 2;
        internal const int SecondaryCount = 3;

        // Experience factor from age: Min at the minimum age, Min + Range at the maximum age.
        internal const float MinAgeExperienceFactor = 0.5f;
        internal const float AgeExperienceFactorRange = 0.5f;

        // Random ±10% on the skill bonus so duplicate templates aren't clones.
        internal const float SkillJitterMin = 0.9f;
        internal const float SkillJitterMax = 1.1f;

        // Settings give skill bonuses in percent.
        internal const float PercentToFraction = 0.01f;

        // Skill cap = setting × (Base + AgeFactor × age factor).
        internal const float SkillCapBaseFactor = 0.75f;
        internal const float SkillCapAgeFactor = 0.25f;

        // Age factor from which one more secondary skill is raised.
        internal const float ExtraSecondaryAgeFactor = 0.85f;

        // Culture signature skill gets this share of the secondary bonus.
        internal const float CultureSkillBonusFactor = 0.66f;

        // Same formula as HeroDeveloper.SetInitialLevelFromSkills (private): xp = Offset + Σ Factor × skill^Exponent.
        internal const float LevelXpOffset = -2000f;
        internal const float LevelXpSkillFactor = 2f;
        internal const float LevelXpSkillExponent = 2.2f;
        internal const int MaxLevel = 62;

        // Learning limit = (attribute - 1) × SkillPerAttributePoint + focus × SkillPerFocusPoint.
        internal const int SkillPerFocusPoint = 30;
        internal const int SkillPerAttributePoint = 10;

        // About one attribute point per this much skill, for a vanilla feel.
        internal const int SkillPerVanillaAttribute = 40;
    }
}
