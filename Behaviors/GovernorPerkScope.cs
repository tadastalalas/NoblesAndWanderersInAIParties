namespace WanderersInParties.Behaviors;

// Where a governor perk does something for the fief.
internal enum GovernorPerkScope
{
    Both,
    CastleOnly,
    TownOnly,
    PortTown,
    AnyPort,
    CoastalVillages,
    SiegeOnly,
    Ignored,
}
