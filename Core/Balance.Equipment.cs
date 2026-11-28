namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Equipment
    {
        // A promoted noble copies the gear of a random lord among the best-matching donors (same clan, kingdom, gender first).
        internal const int NobleDonorTopCount = 5;

        // Troop tier of a hero for the troop kit: ceil((level - TierLevelOffset) / LevelsPerTier), clamped to MinKitTier..MaxKitTier.
        internal const float TierLevelOffset = 5f;
        internal const float LevelsPerTier = 5f;

        // The troop kit only copies troops of these tiers (never recruit gear, never top-tier gear).
        internal const int MinKitTier = 3;
        internal const int MaxKitTier = 5;

        // A bow or crossbow always comes with this many ammo stacks (kit and buying).
        internal const int AmmoStacksPerLauncher = 2;

        // Throwing as the best weapon skill: this many stacks of throwing weapons in the kit.
        internal const int ThrownStacksWhenMain = 2;

        // Gear replaced by a kit is sold: this share of its value goes to the lord.
        internal const float OldGearSaleRatio = 0.5f;
    }
}
