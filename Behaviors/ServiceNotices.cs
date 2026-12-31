using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// Part of the public API (Docs\Api.md): never rename.
internal static class NoticeKinds
{
    internal const string Hired = "Hired";
    internal const string Leaving = "Leaving";
    internal const string Left = "Left";
    internal const string Promoted = "Promoted";
    internal const string ReleaseEnded = "ReleaseEnded";
}

// Why he leaves or left. Part of the public API, and saved (wip_departures): never rename.
internal static class LeaveReasons
{
    internal const string Request = "Request";
    internal const string UnpaidWages = "UnpaidWages";
    internal const string ContractEnded = "ContractEnded";
    internal const string OverLimit = "OverLimit";
    internal const string MinorFaction = "MinorFaction";
    internal const string ClanDestroyed = "ClanDestroyed";
    internal const string BadRelation = "BadRelation";
    internal const string Dismissed = "Dismissed";
    internal const string BecameLord = "BecameLord";
    internal const string Other = "Other";
}

// Why a pending departure will not happen any more. Part of the public API: never rename.
internal static class ReleaseEndReasons
{
    internal const string Died = "Died";
    internal const string BecameLord = "BecameLord";
    internal const string OtherClan = "OtherClan";
    internal const string PartnerIsNoble = "PartnerIsNoble";
    internal const string Bound = "Bound";
}

// Part of the public API: never rename.
internal static class PromotionReasons
{
    internal const string Merit = "Merit";
    internal const string Chosen = "Chosen";
    internal const string Family = "Family";
    internal const string Partner = "Partner";
}

// WIP-FEATURE: Other mods hear about hires, departures and promotions of wanderers (WanderersIntegration.RegisterListener) | gate: always
// Notices wait in a queue until the next map tick with time running, or until right before a save: never inside our own loops, so
// a listener may ask for a release. The queue belongs to the behavior (one per campaign), the listeners stay.
internal sealed class ServiceNotices
{
    // A listener that answers every notice with a new one must not hang the game; the rest goes out on the next tick.
    private const int MaxPerDelivery = 1000;

    private static readonly Dictionary<string, Action<string, Hero, Clan, string>> Listeners = [];

    private readonly Queue<Notice> _queue = new();
    private bool _delivering;

    internal static bool Register(string? modId, Action<string, Hero, Clan, string>? listener)
    {
        if (string.IsNullOrEmpty(modId) || listener == null) return false;
        Listeners[modId!] = listener;
        if (WipLog.IsDebugEnabled) WipLog.Debug($"[api] {modId} listens.");
        return true;
    }

    internal static bool Remove(string? modId) => !string.IsNullOrEmpty(modId) && Listeners.Remove(modId!);

    // clan can only be null for ReleaseEnded, when the clan he was leaving is gone.
    internal static void Raise(string kind, Hero hero, Clan? clan, string reason) =>
        WanderersInPartiesBehavior.Instance?.Notices._queue.Enqueue(new Notice(kind, hero, clan, reason));

    // He left his clan this very moment, and the other mods haven't heard it yet. Nobody hires him before they have: Bellum Civile
    // brings the children only to parents who are still free then.
    internal static bool IsLeaveUntold(Hero hero)
    {
        ServiceNotices? notices = WanderersInPartiesBehavior.Instance?.Notices;
        if (notices == null || notices._queue.Count == 0) return false;
        foreach (Notice notice in notices._queue)
        {
            if (notice.Hero == hero && notice.Kind == NoticeKinds.Left) return true;
        }
        return false;
    }

    internal void Deliver()
    {
        if (_delivering || _queue.Count == 0) return;
        _delivering = true;
        try
        {
            for (int i = 0; i < MaxPerDelivery && _queue.Count > 0; i++)
                Deliver(_queue.Dequeue());
        }
        finally
        {
            _delivering = false;
        }
        if (_queue.Count > 0) WipLog.Warn($"[api] More than {MaxPerDelivery} notices at once; {_queue.Count} wait.");
    }

    private static void Deliver(Notice notice)
    {
        if (WipLog.IsDebugEnabled) WipLog.Debug($"[api] {notice.Kind} {notice.Reason}: {notice.Hero.Name}, {notice.Clan?.Name}.");
        if (Listeners.Count == 0) return;

        // Copy: a listener may register or remove one.
        foreach (KeyValuePair<string, Action<string, Hero, Clan, string>> listener in new List<KeyValuePair<string, Action<string, Hero, Clan, string>>>(Listeners))
        {
            try
            {
                listener.Value(notice.Kind, notice.Hero, notice.Clan!, notice.Reason);
            }
            catch (Exception e)
            {
                Listeners.Remove(listener.Key);
                WipLog.Error($"[api] The listener of {listener.Key} failed; it is not called again until it registers again", e);
            }
        }
    }

    private readonly struct Notice(string kind, Hero hero, Clan? clan, string reason)
    {
        public string Kind { get; } = kind;
        public Hero Hero { get; } = hero;
        public Clan? Clan { get; } = clan;
        public string Reason { get; } = reason;
    }
}
