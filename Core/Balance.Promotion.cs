namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Promotion
    {
        // Vanilla DefaultPregnancyModel soft cap of living lords (children included): Base + PerTier × clan tier.
        internal const int NobleCapBase = 4;
        internal const int NobleCapPerTier = 4;

        // A party role divides the battles-won and enemies-defeated requirements by this (rounded up).
        internal const int RoleRequirementDivisor = 2;
    }
}
