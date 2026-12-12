namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class BattleRecords
    {
        // A battle counts for a side only if the enemy side had at least this many healthy troops at the start.
        internal const int MinEnemyTroops = 5;
    }
}
