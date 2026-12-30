using System;
using System.Collections.Generic;
using System.Globalization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Service records of wanderers: hire day (AI and player, counted per clan, not per party), contract end (AI hires), the lord he serves now (his clan party's leader), one hire per lord per season, unpaid wage days per party and per wanderer governor, promotion records | gate: always (data only)
public sealed class ServiceRecordsBehavior : CampaignBehaviorBase
{
    private const char RecordSeparator = '|';
    private const int RecordFieldCount = 7;
    private const int NoYears = -1;
    private const string HeroUnpaidPrefix = "hero:";

    // Hero id -> campaign day (CampaignTime.ToDays) his service with his current clan started (AI and player hires).
    // Days as float: Dictionary<string, float> is a basic save container in every supported version.
    private Dictionary<string, float> _hireDay = [];

    // Hero id -> campaign day the contract ends (AI hires only).
    private Dictionary<string, float> _contractEnd = [];

    // Hero id -> hiring lord id. No longer written: the payer is the lord he serves now (GetServedLord); older saves' entries
    // only name the lord of the backfilled hire event.
    private Dictionary<string, string> _payer = [];

    // Lord id -> season index (year × seasons + season) of his last hire.
    private Dictionary<string, int> _lordLastHireSeason = [];

    // Party id, or "hero:" + hero id of a wanderer who governs -> days with unpaid wages in the current season.
    private Dictionary<string, int> _partyUnpaidDays = [];

    // Hero id -> "clanId|leaderId|year|years|won|defeated|placeId" (years -1 = unknown, placeId empty = no recorded victory).
    private Dictionary<string, string> _promotions = [];

    // Clan id -> year of its last AI promotion.
    private Dictionary<string, int> _clanLastPromotionYear = [];

    // Hero id -> service history "kind|day|lordId|clanId" entries joined by ';', oldest first (kind = ServiceEventKind number).
    private Dictionary<string, string> _history = [];

    // Season index of the last seasonal review: a load can move the daily tick so day 0 of a season ticks twice.
    private int _lastReviewSeason = -1;

    internal static ServiceRecordsBehavior? Instance { get; private set; }

    public ServiceRecordsBehavior()
    {
        Instance = this;
    }

    public override void RegisterEvents()
    {
        CampaignEvents.NewCompanionAdded.AddNonSerializedListener(this, OnNewCompanionAdded);
        CampaignEvents.CompanionRemoved.AddNonSerializedListener(this, OnCompanionRemoved);
        CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this, OnHeroKilled);
        CampaignEvents.OnGameLoadedEvent.AddNonSerializedListener(this, OnGameLoaded);
    }

    // Keys: wip_servicerecords_hireday, _contractend, _payer, _lordlasthireseason, _partyunpaiddays, _promotions, _clanlastpromotionyear, _lastreviewseason, _history
    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("wip_servicerecords_hireday", ref _hireDay);
        dataStore.SyncData("wip_servicerecords_contractend", ref _contractEnd);
        dataStore.SyncData("wip_servicerecords_payer", ref _payer);
        dataStore.SyncData("wip_servicerecords_lordlasthireseason", ref _lordLastHireSeason);
        dataStore.SyncData("wip_servicerecords_partyunpaiddays", ref _partyUnpaidDays);
        dataStore.SyncData("wip_servicerecords_promotions", ref _promotions);
        dataStore.SyncData("wip_servicerecords_clanlastpromotionyear", ref _clanLastPromotionYear);
        dataStore.SyncData("wip_servicerecords_lastreviewseason", ref _lastReviewSeason);
        dataStore.SyncData("wip_servicerecords_history", ref _history);
        _history ??= [];
        _hireDay ??= [];
        _contractEnd ??= [];
        _payer ??= [];
        _lordLastHireSeason ??= [];
        _partyUnpaidDays ??= [];
        _promotions ??= [];
        _clanLastPromotionYear ??= [];
    }

    private void OnNewCompanionAdded(Hero hero)
    {
        if (hero == null || !hero.IsWanderer) return;
        _hireDay[hero.StringId] = Today;
        Clan? clan = hero.CompanionOf;
        if (clan == null) return;
        AddHistory(hero, ServiceEventKind.Hired, (int)Today, clan.Leader, clan);

        // Hired while he still waited to leave another clan, or to go home.
        WanderersInPartiesBehavior.Instance?.Contracts.EndRelease(hero, ReleaseEndReasons.OtherClan);
        ServiceNotices.Raise(NoticeKinds.Hired, hero, clan, string.Empty);
    }

    // The game or another mod took him out of the clan; our own departures are recorded by ContractService. Death has vanilla's
    // own log line, a companion given his own clan has vanilla's; promotion writes its own event.
    private void OnCompanionRemoved(Hero hero, RemoveCompanionAction.RemoveCompanionDetail detail)
    {
        if (hero == null || hero == HeroCleanupUtility.Releasing) return;
        if (detail == RemoveCompanionAction.RemoveCompanionDetail.Death)
        {
            EndService(hero);
            return;
        }

        // The event doesn't name the clan. Without a recorded hire: the player's, because AI hires are recorded and the game raises
        // the event for his companions only.
        Clan? clan = GetHiringClan(hero) ?? Clan.PlayerClan;
        if (detail != RemoveCompanionAction.RemoveCompanionDetail.ByTurningToLord) RecordDeparture(hero, null);
        EndService(hero);
        // Still a wanderer here, also with ByTurningToLord: vanilla changes that right after the event.
        if (clan != null && hero.IsWanderer)
            WanderersInPartiesBehavior.Instance?.Contracts.MarkLeft(hero, clan, detail switch
            {
                RemoveCompanionAction.RemoveCompanionDetail.Fire => LeaveReasons.Dismissed,
                RemoveCompanionAction.RemoveCompanionDetail.ByTurningToLord => LeaveReasons.BecameLord,
                _ => LeaveReasons.Other
            });
    }

    private void OnHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
    {
        if (victim == null) return;
        EndService(victim);
        WanderersInPartiesBehavior.Instance?.Contracts.EndRelease(victim, ReleaseEndReasons.Died);
    }

    // Saves from before the contract system: every employed AI wanderer starts a contract today.
    private void OnGameLoaded(CampaignGameStarter starter)
    {
        BackfillHistory();
        List<Clan> clans = ClanRules.SnapshotClans();
        for (int i = 0; i < clans.Count; i++)
        {
            if (!ClanRules.IsManaged(clans[i])) continue;
            List<Hero> wanderers = ClanRules.GetWanderers(clans[i]);
            for (int j = 0; j < wanderers.Count; j++)
                EnsureContract(wanderers[j]);
        }
    }

    internal static int CurrentSeasonIndex
    {
        get
        {
            CampaignTime now = CampaignTime.Now;
            return now.GetYear * CampaignTime.SeasonsInYear + (int)now.GetSeasonOfYear;
        }
    }

    // Whole days: the daily tick's hour moves after a load, so contracts and service years compare by day, not by hour.
    private static float Today => (float)Math.Floor(CampaignTime.Now.ToDays);

    // True once per season, on its first day: the caller runs the seasonal review.
    internal bool TryStartSeasonReview()
    {
        if (CampaignTime.Now.GetDayOfSeason != 0) return false;
        int season = CurrentSeasonIndex;
        if (season == _lastReviewSeason) return false;
        _lastReviewSeason = season;
        return true;
    }

    #region Hire and contract
    internal bool HasHiredThisSeason(Hero lord) =>
        _lordLastHireSeason.TryGetValue(lord.StringId, out int season) && season == CurrentSeasonIndex;

    internal void StartContract(Hero wanderer, Hero payer)
    {
        if (!_hireDay.ContainsKey(wanderer.StringId)) _hireDay[wanderer.StringId] = Today;
        SetHiringLord(wanderer, payer);
        RenewContract(wanderer);
    }

    internal void MarkHired(Hero lord) => _lordLastHireSeason[lord.StringId] = CurrentSeasonIndex;

    internal void RenewContract(Hero wanderer) =>
        _contractEnd[wanderer.StringId] = Today + ModSettings.ContractYears * CampaignTime.DaysInYear;

    // An employed AI wanderer without a contract (older save, other mods' hires) gets one from today.
    internal void EnsureContract(Hero wanderer)
    {
        Clan? clan = wanderer.CompanionOf;
        if (clan?.Leader == null || _contractEnd.ContainsKey(wanderer.StringId)) return;
        StartContract(wanderer, clan.Leader);
    }

    internal bool IsContractExpired(Hero wanderer) =>
        !_contractEnd.TryGetValue(wanderer.StringId, out float end) || end <= Today;

    private Hero? GetPayer(Hero wanderer) =>
        _payer.TryGetValue(wanderer.StringId, out string id) ? Hero.Find(id) : null;

    // The lord a companion serves now: the player for player companions; else the lord who leads the clan party he rides with,
    // null when he rides in none (waiting, prisoner, garrison) or a hired wanderer leads it (then the clan leader pays).
    // Wages, renewals and the encyclopedia follow him.
    internal static Hero? GetServedLord(Hero wanderer)
    {
        Clan? clan = wanderer.CompanionOf;
        if (clan == null) return null;
        if (clan == Clan.PlayerClan) return clan.Leader;
        Hero? leader = wanderer.PartyBelongedTo?.LeaderHero;
        return leader != null && leader.Clan == clan && !ClanRules.IsHiredAiWanderer(leader) ? leader : null;
    }

    // Days since he joined his current clan; -1 when not recorded.
    internal float GetServiceDays(Hero wanderer) =>
        _hireDay.TryGetValue(wanderer.StringId, out float start) ? Today - start : NoYears;

    internal int GetServiceYears(Hero wanderer)
    {
        float days = GetServiceDays(wanderer);
        return days < 0f ? NoYears : (int)(days / CampaignTime.DaysInYear);
    }

    // Service ended (departure, death, promotion): hire day and contract are dropped; battle and promotion records stay.
    internal void EndService(Hero hero)
    {
        _hireDay.Remove(hero.StringId);
        _contractEnd.Remove(hero.StringId);
        _payer.Remove(hero.StringId);
    }
    #endregion

    #region Unpaid wages
    internal void AddUnpaidDay(MobileParty party) => AddUnpaidDay(party.StringId);

    internal void AddUnpaidDay(Hero governor) => AddUnpaidDay(HeroUnpaidPrefix + governor.StringId);

    internal int GetUnpaidDays(MobileParty party) => GetUnpaidDays(party.StringId);

    internal int GetUnpaidDays(Hero governor) => GetUnpaidDays(HeroUnpaidPrefix + governor.StringId);

    private void AddUnpaidDay(string key)
    {
        _partyUnpaidDays.TryGetValue(key, out int days);
        _partyUnpaidDays[key] = days + 1;
    }

    private int GetUnpaidDays(string key) => _partyUnpaidDays.TryGetValue(key, out int days) ? days : 0;

    internal void ResetUnpaidDays() => _partyUnpaidDays.Clear();
    #endregion

    #region Promotion
    internal bool PromotedThisYear(Clan clan) =>
        _clanLastPromotionYear.TryGetValue(clan.StringId, out int year) && year == CampaignTime.Now.GetYear;

    internal void RecordPromotion(Hero hero, Clan clan, Hero leader, int years, int won, int defeated, Settlement? place, bool countsForClanYear)
    {
        int year = CampaignTime.Now.GetYear;
        _promotions[hero.StringId] = string.Join(RecordSeparator.ToString(),
            clan.StringId, leader.StringId, year.ToString(CultureInfo.InvariantCulture), years.ToString(CultureInfo.InvariantCulture),
            won.ToString(CultureInfo.InvariantCulture), defeated.ToString(CultureInfo.InvariantCulture), place?.StringId ?? string.Empty);
        if (countsForClanYear) _clanLastPromotionYear[clan.StringId] = year;
        AddHistory(hero, ServiceEventKind.Promoted, (int)Today, leader, clan);
    }

    internal bool HasPromotionRecord(Hero hero) => hero != null && _promotions.ContainsKey(hero.StringId);

    // The encyclopedia sentence of a raised wanderer, built only from recorded data; null without a record.
    internal TextObject? GetPromotionText(Hero hero)
    {
        if (hero == null || !_promotions.TryGetValue(hero.StringId, out string record)) return null;
        string[] parts = record.Split(RecordSeparator);
        if (parts.Length != RecordFieldCount) return null;

        Clan? clan = Campaign.Current.CampaignObjectManager.Find<Clan>(parts[0]);
        Hero? leader = Hero.Find(parts[1]);
        if (clan == null || leader == null
            || !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int year)
            || !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int years)
            || !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int won)
            || !int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int defeated))
            return null;

        Settlement? place = parts[6].Length > 0 ? Settlement.Find(parts[6]) : null;
        return Texts.PromotionRecord(clan.Name, leader.Name, year, years, won, defeated, place?.Name);
    }
    #endregion

    #region Service history
    private const char HistorySeparator = ';';
    private const int HistoryFieldCount = 4;

    private void AddHistory(Hero hero, ServiceEventKind kind, int day, Hero? lord, Clan clan)
    {
        string entry = Format(new ServiceEvent(kind, day, lord?.StringId ?? string.Empty, clan.StringId));
        _history[hero.StringId] = _history.TryGetValue(hero.StringId, out string old) && old.Length > 0
            ? old + HistorySeparator + entry
            : entry;
    }

    private static string Format(ServiceEvent e) =>
        string.Join(RecordSeparator.ToString(), ((int)e.Kind).ToString(CultureInfo.InvariantCulture),
            e.Day.ToString(CultureInfo.InvariantCulture), e.LordId, e.ClanId);

    // An AI hire raises the companion event before the contract names the hiring lord: today's hire event gets him.
    private void SetHiringLord(Hero wanderer, Hero lord)
    {
        List<ServiceEvent> events = GetHistory(wanderer);
        if (events.Count == 0) return;
        ServiceEvent last = events[events.Count - 1];
        if (last.Kind != ServiceEventKind.Hired || last.Day != (int)Today || last.LordId == lord.StringId) return;
        events[events.Count - 1] = new ServiceEvent(last.Kind, last.Day, lord.StringId, last.ClanId);
        SaveHistory(wanderer, events);
    }

    // Only after a recorded hire, so the paths that end a service never write it twice. clan: fallback without a recorded hire clan.
    // In anger always: he must refuse that clan, also when his hire was never recorded.
    internal void RecordDeparture(Hero hero, Clan? clan, bool inAnger = false)
    {
        Clan? hiredBy = GetHiringClan(hero);
        if (hiredBy == null && !inAnger && !IsLastEventHire(hero)) return;
        Clan? from = hiredBy ?? clan;
        if (from != null) AddHistory(hero, inAnger ? ServiceEventKind.LeftInAnger : ServiceEventKind.Left, (int)Today, null, from);
    }

    private bool IsLastEventHire(Hero hero)
    {
        List<ServiceEvent> events = GetHistory(hero);
        return events.Count > 0 && events[events.Count - 1].Kind == ServiceEventKind.Hired;
    }

    // The clan of his last recorded hire while that service lasts, else null.
    private Clan? GetHiringClan(Hero hero)
    {
        List<ServiceEvent> events = GetHistory(hero);
        return events.Count > 0 && events[events.Count - 1].Kind == ServiceEventKind.Hired
            ? Campaign.Current.CampaignObjectManager.Find<Clan>(events[events.Count - 1].ClanId)
            : null;
    }

    // He left this clan in anger less than Balance.Hiring.AngerDays ago.
    internal bool LeftInAnger(Hero wanderer, Clan? clan)
    {
        if (clan == null) return false;
        List<ServiceEvent> events = GetHistory(wanderer);
        for (int i = events.Count - 1; i >= 0; i--)
        {
            if (events[i].Kind == ServiceEventKind.LeftInAnger && events[i].ClanId == clan.StringId)
                return Today - events[i].Day < Balance.Hiring.AngerDays;
        }
        return false;
    }

    // Saves from before the history: an employed wanderer with a recorded hire day gets his hire event.
    private void BackfillHistory()
    {
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero hero = heroes[i];
            Clan? clan = hero.CompanionOf;
            if (clan == null || !hero.IsWanderer || _history.ContainsKey(hero.StringId)
                || !_hireDay.TryGetValue(hero.StringId, out float day)) continue;
            AddHistory(hero, ServiceEventKind.Hired, (int)day, GetPayer(hero) ?? clan.Leader, clan);
        }
    }

    internal List<ServiceEvent> GetHistory(Hero hero)
    {
        List<ServiceEvent> events = [];
        if (hero == null || !_history.TryGetValue(hero.StringId, out string record) || string.IsNullOrEmpty(record)) return events;

        string[] entries = record.Split(HistorySeparator);
        for (int i = 0; i < entries.Length; i++)
        {
            string[] parts = entries[i].Split(RecordSeparator);
            if (parts.Length != HistoryFieldCount
                || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int kind)
                || !Enum.IsDefined(typeof(ServiceEventKind), kind)
                || !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day))
                continue;
            events.Add(new ServiceEvent((ServiceEventKind)kind, day, parts[2], parts[3]));
        }
        return events;
    }

    private void SaveHistory(Hero hero, List<ServiceEvent> events)
    {
        string[] entries = new string[events.Count];
        for (int i = 0; i < events.Count; i++)
            entries[i] = Format(events[i]);
        _history[hero.StringId] = string.Join(HistorySeparator.ToString(), entries);
    }
    #endregion
}
