using System;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties;

// WIP-FEATURE: Public API for other mods (found by name, see Docs\Api.md): send a wanderer away, hear about hires, departures and promotions, ask whether a wanderer refuses an employer, ask for two settings about free wanderers | gate: always
// Released: never change or remove a member, only add. Only types of the game and of .NET. No call throws.
public static class WanderersIntegration
{
    public static readonly int ApiVersion = 2;

    private const string Released = "Released";
    private const string Pending = "Pending";
    private const string Refused = "Refused";

    // Released: he has left (or had no clan). Pending: he leaves as soon as he can. Refused: he can't be sent away by us.
    public static string RequestRelease(string modId, Hero wanderer, bool inAnger)
    {
        try
        {
            ContractService? contracts = Campaign.Current == null ? null : WanderersInPartiesBehavior.Instance?.Contracts;
            if (contracts == null || wanderer == null || !wanderer.IsAlive || wanderer.IsChild || !wanderer.IsWanderer
                || wanderer.Clan?.Leader == wanderer)
                return Refused;

            string answer = contracts.Depart(wanderer, LeaveReasons.Request, inAnger) ? Released : Pending;
            if (WipLog.IsDebugEnabled) WipLog.Debug($"[api] {modId} asked to release {wanderer.Name}{(inAnger ? " in anger" : string.Empty)}: {answer}.");
            return answer;
        }
        catch (Exception e)
        {
            WipLog.Error($"[api] RequestRelease of {modId} failed", e);
            return Refused;
        }
    }

    // He still works for his clan, but waits to leave it. Also right after a load.
    public static bool IsLeaving(Hero hero)
    {
        try
        {
            return Campaign.Current != null && hero?.Clan != null && WanderersInPartiesBehavior.Instance?.IsLeaving(hero) == true;
        }
        catch (Exception e)
        {
            WipLog.Error("[api] IsLeaving failed", e);
            return false;
        }
    }

    // listener(kind, wanderer, clan, reason). The same id replaces the listener before.
    public static bool RegisterListener(string modId, Action<string, Hero, Clan, string> listener) => ServiceNotices.Register(modId, listener);

    public static bool RemoveListener(string modId) => ServiceNotices.Remove(modId);

    // He would not work for this employer: he left that clan in anger less than a year ago, or the relation of the two is too bad.
    // The same rule for AI lords and the player. Ask for each one of a couple: AI lords hire both or nobody.
    public static bool RefusesToServe(Hero wanderer, Hero employer) =>
        Read(nameof(RefusesToServe), () => Campaign.Current != null && wanderer != null && employer != null && HiringPrice.Refuses(wanderer, employer), false);

    // The setting Wanderer Continuity as it is now: on = no free wanderer disappears by himself. When it can't be read: on, so nobody is removed.
    public static bool IsWandererContinuityEnabled() => Read(nameof(IsWandererContinuityEnabled), static () => ModSettings.WandererContinuity, true);

    // The setting Culture-Matched Spawns as it is now: on = we move free wanderers to towns of their culture instead of the game's random swap.
    public static bool IsTavernCultureMatchEnabled() => Read(nameof(IsTavernCultureMatchEnabled), static () => ModSettings.TavernCultureMatch, false);

    private static bool Read(string call, Func<bool> answer, bool fallback)
    {
        try
        {
            return answer();
        }
        catch (Exception e)
        {
            WipLog.Error($"[api] {call} failed", e);
            return fallback;
        }
    }
}
