namespace WanderersInParties.Behaviors;

// Saved as its number: append only.
internal enum ServiceEventKind
{
    Hired = 0,
    Left = 1,
    Promoted = 2,
    LeftInAnger = 3,
}

// One line of a wanderer's service history (encyclopedia hero page, right side). Lord = the hero he served or who raised him.
internal readonly struct ServiceEvent(ServiceEventKind kind, int day, string lordId, string clanId)
{
    public ServiceEventKind Kind { get; } = kind;
    public int Day { get; } = day;
    public string LordId { get; } = lordId;
    public string ClanId { get; } = clanId;
}
