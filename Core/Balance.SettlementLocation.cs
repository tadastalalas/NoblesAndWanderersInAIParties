namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class SettlementLocation
    {
        // Vanilla fallback clothing color for heroes without a faction (also used by town roaming nobles).
        internal const uint DefaultClothingColor = 4291609515U;

        // A hero visited from the town menu stays at the tavern / hall this long before roaming the streets again.
        internal const float VisitHoldHours = 1f;
    }
}
