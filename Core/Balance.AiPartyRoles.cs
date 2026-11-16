namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class AiPartyRoles
    {
        // Roles one hero may hold at once until the game's own limit is read on session launch.
        internal const int DefaultRolesPerHero = 2;

        // Roles are only handed out when the party has at least this many heroes (leader + one more).
        internal const int MinPartyHeroes = 2;
    }
}
