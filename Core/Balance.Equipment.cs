namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Equipment
    {
        // A promoted noble copies the gear of a random lord among the best-matching donors (same clan, kingdom, gender first).
        internal const int NobleDonorTopCount = 5;

        // Troop tier of a hero for the troop kit: ceil((level - TierLevelOffset) / LevelsPerTier), capped by the game's max tier.
        internal const float TierLevelOffset = 5f;
        internal const float LevelsPerTier = 5f;
    }
}
