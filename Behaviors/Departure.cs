using System.Globalization;

namespace WanderersInParties.Behaviors;

// A departure that has to wait: the clan he leaves, why, whether he is angry, whether the player was told that he waits, and the
// campaign hour he gives up the alley he runs (NoAlley: not set). Saved as "clanId|reason|0 or 1|0 or 1|hour" (wip_departures).
internal readonly struct Departure(string clanId, string reason, bool inAnger, bool isAnnounced = false, int alleyHour = Departure.NoAlley)
{
    internal const int NoAlley = 0;

    private const char Separator = '|';
    private const int FieldCount = 5;
    private const string YesField = "1";
    private const string NoField = "0";

    public string ClanId { get; } = clanId;
    public string Reason { get; } = reason;
    public bool InAnger { get; } = inAnger;
    public bool IsAnnounced { get; } = isAnnounced;
    public int AlleyHour { get; } = alleyHour;

    internal Departure Angry() => new(ClanId, Reason, true, IsAnnounced, AlleyHour);

    internal Departure WithReason(string newReason) => new(ClanId, newReason, InAnger, IsAnnounced, AlleyHour);

    internal Departure Announced() => new(ClanId, Reason, InAnger, true, AlleyHour);

    internal Departure WithAlleyHour(int hour) => new(ClanId, Reason, InAnger, IsAnnounced, hour);

    public override string ToString() => string.Join(Separator.ToString(), ClanId, Reason, Format(InAnger), Format(IsAnnounced),
        AlleyHour.ToString(CultureInfo.InvariantCulture));

    // A record that can't be read counts as a departure of an older save.
    internal static Departure Parse(string? record)
    {
        string[] parts = (record ?? string.Empty).Split(Separator);
        return parts.Length == FieldCount && int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hour)
            ? new Departure(parts[0], parts[1], parts[2] == YesField, parts[3] == YesField, hour)
            : new Departure(string.Empty, LeaveReasons.Other, false);
    }

    private static string Format(bool value) => value ? YesField : NoField;
}
