using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Wanderer contracts: seasonal reviews (unpaid wages, clan over its companion limit), summer renewals (paid again by the lord who leads the clan party he rides with, else the clan leader, when the wanderer still has a reason, such as leading a party, and the payer can afford him), wanderers of minor factions and destroyed clans go home (a prisoner once he is free); no random firing; repairs a wanderer held prisoner without a clan and one left with no party and no settlement (load + hourly) | gate: managed AI clans
// WIP-FEATURE: One way out of a clan for every wanderer, the player's companions included (reviews, dismissal, bad relation, WanderersIntegration.RequestRelease): he keeps his gear and goes home, or waits until he can leave; a couple leaves together, on the same day and to the same town; our own reviews and the bad relation rule keep one who is married to a noble of the clan or bound by Bellum Civile | gate: always
internal class ContractService
{
    private readonly PromotionService _promotionService;
    private readonly List<Hero> _limbo = [];
    private bool _clanlessPrisonerTaken;
    private bool _retryNextTick;

    // Those who wait to be sent home. Most still work for the clan they are leaving; one released by a destroyed clan has none.
    internal List<Hero> PendingCleanup { get; set; } = [];

    // Hero id -> Departure, for those in PendingCleanup who still have a clan to leave. Missing for departures of older saves.
    internal Dictionary<string, string> Departures { get; set; } = [];

    internal ContractService(PromotionService promotionService)
    {
        _promotionService = promotionService;
    }

    // First day of every season (the caller guards it to once per season); the campaign starts in summer.
    internal void RunSeasonalReview()
    {
        CampaignTime now = CampaignTime.Now;
        bool summer = now.GetSeasonOfYear == CampaignTime.Seasons.Summer;
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        if (records == null) return;

        List<Clan> clans = ClanRules.SnapshotClans();
        for (int i = 0; i < clans.Count; i++)
        {
            Clan clan = clans[i];
            if (!ClanRules.IsAi(clan)) continue;
            try
            {
                if (clan.IsMinorFaction)
                {
                    if (summer) SendAllHome(clan);
                    continue;
                }

                DepartForUnpaidWages(clan, records);
                if (summer)
                {
                    RenewContracts(clan, records);
                    _promotionService.ReviewPromotion(clan);
                }
                TrimOverLimit(clan);
            }
            catch (Exception e)
            {
                WipLog.Error($"Error in the seasonal review of {clan.Name}", e);
            }
        }
        records.ResetUnpaidDays();
    }

    // Daily, per managed clan: count the days each war party could not pay its wages this season.
    internal static void CountUnpaidWages(Clan clan)
    {
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        if (records == null) return;
        MBReadOnlyList<WarPartyComponent> parties = clan.WarPartyComponents;
        for (int i = 0; i < parties.Count; i++)
        {
            MobileParty party = parties[i].MobileParty;
            if (party != null && party.IsActive && party.HasUnpaidWages > 0f) records.AddUnpaidDay(party);
        }
    }

    private void DepartForUnpaidWages(Clan clan, ServiceRecordsBehavior records)
    {
        int limit = ModSettings.UnpaidWageDays;
        List<Hero> leaving = [];
        MBReadOnlyList<WarPartyComponent> parties = clan.WarPartyComponents;
        for (int i = 0; i < parties.Count; i++)
        {
            MobileParty party = parties[i].MobileParty;
            if (party == null || records.GetUnpaidDays(party) < limit) continue;

            TroopRoster roster = party.MemberRoster;
            for (int j = 0; j < roster.Count; j++)
            {
                CharacterObject c = roster.GetCharacterAtIndex(j);
                Hero? h = c.IsHero ? c.HeroObject : null;
                if (h != null && h.IsWanderer && h.CompanionOf == clan) leaving.Add(h);
            }
        }

        // Wanderers the clan leader didn't pay as governors.
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
        {
            if (records.GetUnpaidDays(wanderers[i]) >= limit && !leaving.Contains(wanderers[i])) leaving.Add(wanderers[i]);
        }

        // Party leaders last, so that they don't hand the party to someone who leaves too.
        for (int i = 0; i < leaving.Count; i++)
        {
            if (!leaving[i].IsPartyLeader) Depart(leaving[i], LeaveReasons.UnpaidWages);
        }
        for (int i = 0; i < leaving.Count; i++)
        {
            if (leaving[i].IsPartyLeader) Depart(leaving[i], LeaveReasons.UnpaidWages);
        }
    }

    private readonly struct Renewal(Hero wanderer, Hero payer, int price)
    {
        internal Hero Wanderer { get; } = wanderer;
        internal Hero Payer { get; } = payer;
        internal int Price { get; } = price;
    }

    // Expired contracts: renewed and paid again when the wanderer leads a party, holds a party role, governs a fief or is a fighter, the lord
    // he serves now (leader of the clan party he rides with; the clan leader when that is no lord or he rides in none) can afford him under the gold-share rule
    // and he doesn't refuse; otherwise he goes home. No fallback to the clan leader when the party leader can't pay.
    // A couple is judged once: the reason of one is enough for both, and whoever pays for both must afford both.
    private void RenewContracts(Clan clan, ServiceRecordsBehavior records)
    {
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            // He may have left with his partner a moment ago.
            if (w.CompanionOf != clan || IsLeaving(w)) continue;

            // One who is leaving takes his partner along at his next try: nobody is paid again.
            Hero? partner = Households.GetHiredPartner(w);
            if (partner != null && IsLeaving(partner)) continue;

            List<Renewal> due = [];
            AddIfExpired(due, w, clan, records);
            if (partner != null) AddIfExpired(due, partner, clan, records);
            if (due.Count == 0) continue;

            bool reason = HasReasonToRenew(w) || (partner != null && HasReasonToRenew(partner));
            if (reason && CanRenew(due))
            {
                for (int j = 0; j < due.Count; j++)
                {
                    GiveGoldAction.ApplyBetweenCharacters(due[j].Payer, due[j].Wanderer, due[j].Price);
                    records.RenewContract(due[j].Wanderer);
                    if (WipLog.IsDebugEnabled) WipLog.Debug($"{due[j].Payer.Name} renewed the contract of {due[j].Wanderer.Name} for {due[j].Price} gold.");
                }
                continue;
            }

            Renewal first = due[0];
            if (WipLog.IsDebugEnabled) WipLog.Debug($"Contract of {first.Wanderer.Name} with {clan.Name} not renewed (reason {reason}, price {first.Price}, payer gold {first.Payer.Gold}, contracts ended {due.Count}).");
            Depart(first.Wanderer, LeaveReasons.ContractEnded);
        }
    }

    private static void AddIfExpired(List<Renewal> due, Hero w, Clan clan, ServiceRecordsBehavior records)
    {
        records.EnsureContract(w);
        Hero? payer = ServiceRecordsBehavior.GetServedLord(w) ?? clan.Leader;
        if (payer == null || !records.IsContractExpired(w)) return;
        due.Add(new Renewal(w, payer, HiringPrice.GetAiPrice(w, payer, payer.PartyBelongedTo ?? w.PartyBelongedTo)));
    }

    private static bool HasReasonToRenew(Hero w) =>
        w.IsPartyLeader || HireReasons.HoldsPartyRole(w) || GovernorRules.IsOnDuty(w) || HireReasons.IsFighter(w);

    private static bool CanRenew(List<Renewal> due)
    {
        for (int i = 0; i < due.Count; i++)
        {
            Hero payer = due[i].Payer;
            long sum = 0;
            for (int j = 0; j < due.Count; j++)
            {
                if (due[j].Payer == payer) sum += due[j].Price;
            }
            if (HiringPrice.Refuses(due[i].Wanderer, payer) || !HiringPrice.CanAfford(payer, sum)) return false;
        }
        return true;
    }

    // A clan over its companion limit (e.g. a new leader without the perks) lets its lowest-merit wanderer go, one per review;
    // one who governs only when all others lead parties, a party leader only when there is nobody else. A couple counts as its better
    // member and with the duties of both; one who would stay anyway (GetReasonToStay) is never chosen.
    private void TrimOverLimit(Clan clan)
    {
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        if (wanderers.Count <= clan.CompanionLimit) return;

        List<Hero> all = [], offDuty = [], notLeading = [];
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            Hero? partner = Households.GetHiredPartner(w);
            if (GetReasonToStay(w, LeaveReasons.OverLimit) != null || (partner != null && PromotionService.FindLowestMerit([partner, w]) == w)) continue;

            all.Add(w);
            if (w.IsPartyLeader || partner?.IsPartyLeader == true) continue;
            notLeading.Add(w);
            if (!GovernorRules.IsOnDuty(w) && (partner == null || !GovernorRules.IsOnDuty(partner))) offDuty.Add(w);
        }

        Hero? worst = PromotionService.FindLowestMerit(offDuty.Count > 0 ? offDuty : notLeading.Count > 0 ? notLeading : all);
        if (worst != null) Depart(worst, LeaveReasons.OverLimit);
    }

    private void SendAllHome(Clan clan)
    {
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
            Depart(wanderers[i], LeaveReasons.MinorFaction);
    }

    // When a clan is actually destroyed its wanderers go home. Vanilla then removes every hero still in the clan (DestroyClanAction:
    // KillCharacterAction.ApplyByRemove on Clan.Heroes, which holds the companions too), so a wanderer whose party is in a battle is
    // released from the clan now and moved home by the hourly retry. A prisoner is never left without a clan (vanilla's AI reads the
    // clan of every hero prisoner): he is freed first, the way vanilla frees a fired companion; while his captor is in a battle or
    // siege he can't be, so he stays in the clan and vanilla removes him with it. Wanderers who already left are handled too.
    internal void OnClanDestroyed(Clan clan)
    {
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        if (clan == null || clan == Clan.PlayerClan || records == null) return;

        List<Hero> wanderers = ClanRules.GetWanderers(clan, includeLeaving: true);
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            if (!HeroCleanupUtility.TryReleasePrisoner(w))
            {
                if (WipLog.IsDebugEnabled) WipLog.Debug($"{w.Name} is held by a party in a battle or siege when {clan.Name} is destroyed: removed with the clan.");
                continue;
            }

            records.RecordDeparture(w, clan, GetDeparture(w).InAnger);
            records.EndService(w);
            if (HeroCleanupUtility.CleanupHeroRoles(w, clanDestroyed: true))
            {
                PendingCleanup.Remove(w);
                MarkLeft(w, clan, LeaveReasons.ClanDestroyed);
                continue;
            }

            if (w.IsPartyLeader) w.PartyBelongedTo?.RemovePartyLeader();
            w.CompanionOf = null; // never a prisoner here (freed above)
            MarkLeft(w, clan, LeaveReasons.ClanDestroyed);
            if (!PendingCleanup.Contains(w)) PendingCleanup.Add(w);
        }
    }

    #region Departure
    // True: he has left (or had no clan). False: he waits and is retried hourly, because heroes are never moved during a battle or
    // siege and so on (HeroCleanupUtility.CleanupHeroRoles). While the player talks, fights or looks at another screen he isn't even
    // tried: other code still works with him then, so he goes on the next map tick. nextTick: the same, for callers inside a game event.
    // One who waits already doesn't leave twice; his anger is remembered.
    // His partner in the same clan leaves with him: if one of them can't, both wait. Some stay when it is only our own idea (GetReasonToStay).
    internal bool Depart(Hero wanderer, string reason, bool inAnger = false, bool nextTick = false)
    {
        Clan? clan = wanderer.Clan;
        if (clan == null) return true;

        if (PendingCleanup.Contains(wanderer))
        {
            if (!Departures.ContainsKey(wanderer.StringId))
            {
                Departures[wanderer.StringId] = new Departure(clan.StringId, reason, inAnger).ToString();
            }
            else if (inAnger)
            {
                Departures[wanderer.StringId] = GetDeparture(wanderer).Angry().ToString();
            }
            if (!IsOwnReason(reason))
            {
                ReplaceOwnReason(wanderer, reason);
                ReplaceOwnReason(Households.GetHiredPartner(wanderer), reason);
            }
            return false;
        }

        if (GetReasonToStay(wanderer, reason) is string stays)
        {
            if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} stays in {clan.Name} ({reason}): {stays}.");
            return false;
        }

        Departure departure = new(clan.StringId, reason, inAnger);
        if (!nextTick && !IsPlayerBusy() && TryLeave(wanderer, departure)) return true;

        // Also when he was just tried: ProcessPending tells the player that he has to wait.
        _retryNextTick = true;
        Wait(wanderer, clan, departure);
        WaitWithPartner(wanderer, clan, reason);
        return false;
    }

    private void Wait(Hero wanderer, Clan clan, Departure departure)
    {
        PendingCleanup.Add(wanderer);
        Departures[wanderer.StringId] = departure.ToString();
        ServiceNotices.Raise(NoticeKinds.Leaving, wanderer, clan, departure.Reason);
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} wants to leave {clan.Name} ({departure.Reason}) and waits.");
    }

    // The partner has an entry of his own (told, alley); his anger is his own, too.
    private void WaitWithPartner(Hero wanderer, Clan clan, string reason)
    {
        Hero? partner = Households.GetHiredPartner(wanderer);
        if (partner != null && !PendingCleanup.Contains(partner)) Wait(partner, clan, new Departure(clan.StringId, reason, false));
    }

    // The player or another mod wants him gone while he waits only because of our own idea: from now on their word counts, and what
    // held him back from our own idea doesn't any more (GetReasonToStay, BellumCompat.CanLeave).
    private void ReplaceOwnReason(Hero? wanderer, string reason)
    {
        if (wanderer == null || !PendingCleanup.Contains(wanderer)) return;
        Departure waiting = GetDeparture(wanderer);
        if (!IsOwnReason(waiting.Reason)) return;

        Departures[wanderer.StringId] = waiting.WithReason(reason).ToString();
        _retryNextTick = true;
    }

    // Our own idea: a review, a minor faction, a bad relation. Not the player, another mod or the end of the clan.
    private static bool IsOwnReason(string reason) =>
        reason is LeaveReasons.ContractEnded or LeaveReasons.UnpaidWages or LeaveReasons.OverLimit or LeaveReasons.BadRelation or LeaveReasons.MinorFaction;

    // Why we don't send him away, null when we may: he is married to a noble of the clan, or Bellum Civile binds him or his partner.
    private static string? GetReasonToStay(Hero wanderer, string reason)
    {
        if (!IsOwnReason(reason)) return null;
        if (Households.IsMarriedToNoble(wanderer)) return ReleaseEndReasons.PartnerIsNoble;
        return BellumCompat.IsBound(wanderer) ? ReleaseEndReasons.Bound : null;
    }

    // The history entry, the message and the notice come when he really leaves: he may die or be raised to a lord before.
    private bool TryLeave(Hero wanderer, Departure departure)
    {
        if (IsOwnReason(departure.Reason) && !BellumCompat.CanLeave(wanderer)) return false;

        Hero? partner = Households.GetHiredPartner(wanderer);
        if (partner == null) return CanGo(wanderer, departure) && Leave(wanderer, departure);

        Departure partnerDeparture = PendingCleanup.Contains(partner) ? GetDeparture(partner) : new Departure(departure.ClanId, departure.Reason, false);
        if (!CanGo(wanderer, departure) || !CanGo(partner, partnerDeparture)) return false;

        // The leader of a party last, so that he doesn't hand it to the one who leaves with him. The second follows the first
        // to his town (HeroCleanupUtility.FindHome).
        bool partnerFirst = wanderer.IsPartyLeader;
        if (partnerFirst) Leave(partner, partnerDeparture);
        bool left = Leave(wanderer, departure);
        if (!partnerFirst) Leave(partner, partnerDeparture);
        return left;
    }

    private static bool CanGo(Hero wanderer, Departure departure) =>
        (!HeroCleanupUtility.RunsPlayerAlley(wanderer) || (departure.AlleyHour != Departure.NoAlley && CurrentHour >= departure.AlleyHour))
        && HeroCleanupUtility.CanLeaveNow(wanderer);

    private bool Leave(Hero wanderer, Departure departure)
    {
        Clan? clan = wanderer.Clan;
        if (!HeroCleanupUtility.CleanupHeroRoles(wanderer)) return false;

        PendingCleanup.Remove(wanderer);
        // Somebody else took him out of the clan while he waited, without telling anybody.
        clan ??= FindClan(departure.ClanId);
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        records?.RecordDeparture(wanderer, clan, departure.InAnger);
        records?.EndService(wanderer);
        if (clan == null) return true;

        MarkLeft(wanderer, clan, departure.Reason);
        // The player gets the game's own message about a companion (HeroCleanupUtility).
        if (clan != Clan.PlayerClan && ModSettings.ShowHireDepartureMessages)
            InformationManager.DisplayMessage(new InformationMessage(Texts.DepartureMessage(wanderer.Name, clan.Name).ToString()));
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} left {clan.Name} ({departure.Reason}{(departure.InAnger ? ", in anger" : string.Empty)}).");
        return true;
    }

    // The only place that tells about "Left": without a saved departure nobody hears "ReleaseEnded" afterwards.
    internal void MarkLeft(Hero wanderer, Clan clan, string reason)
    {
        Departures.Remove(wanderer.StringId);
        ServiceNotices.Raise(NoticeKinds.Left, wanderer, clan, reason);
    }

    // He will not leave any more: he died, was raised to a lord or works for another clan.
    internal void EndRelease(Hero hero, string reason)
    {
        PendingCleanup.Remove(hero);
        if (!Departures.ContainsKey(hero.StringId)) return;

        Clan? clan = FindClan(GetDeparture(hero).ClanId);
        Departures.Remove(hero.StringId);
        ServiceNotices.Raise(NoticeKinds.ReleaseEnded, hero, clan, reason);
    }

    // A wanderer who waits to be sent home: no longer reviewed, counted or hired again by his clan.
    internal bool IsLeaving(Hero hero) => PendingCleanup.Contains(hero);

    // Hourly, and on the next tick after a departure that had to wait for the player. A prisoner waits until he is free; one already
    // left without a clan (older versions) is freed here. Copy: other mods act on the events of a departure.
    internal void ProcessPendingCleanup()
    {
        if (PendingCleanup.Count == 0) return;
        PendingCleanup.RemoveAll(h => h == null);

        List<Hero> waiting = new(PendingCleanup);
        for (int i = 0; i < waiting.Count; i++)
        {
            try
            {
                ProcessPending(waiting[i]);
            }
            catch (Exception e)
            {
                WipLog.Error($"Error while sending {waiting[i].Name} home", e);
            }
        }
    }

    private void ProcessPending(Hero wanderer)
    {
        if (!PendingCleanup.Contains(wanderer)) return;

        Departure departure = GetDeparture(wanderer);
        Clan? clan = wanderer.Clan;
        if (!wanderer.IsAlive)
        {
            EndRelease(wanderer, ReleaseEndReasons.Died);
            return;
        }
        if (!wanderer.IsWanderer)
        {
            EndRelease(wanderer, ReleaseEndReasons.BecameLord);
            return;
        }
        if (clan != null && departure.ClanId.Length > 0 && departure.ClanId != clan.StringId)
        {
            EndRelease(wanderer, ReleaseEndReasons.OtherClan);
            return;
        }
        if (clan != null && GetReasonToStay(wanderer, departure.Reason) is string stays)
        {
            EndRelease(wanderer, stays);
            return;
        }
        if (clan != null && IsPlayerBusy())
        {
            _retryNextTick = true;
            return;
        }

        if (clan == null) HeroCleanupUtility.TryReleasePrisoner(wanderer);
        if (TryLeave(wanderer, departure)) return;
        // Married while he waited, or a save from before couples left together.
        if (clan != null) WaitWithPartner(wanderer, clan, departure.Reason);
        if (clan == Clan.PlayerClan) TellPlayer(wanderer, departure);
    }

    // Once: he has to wait. One who runs an alley stays as long as the game keeps an alley whose leader died, so that the player can
    // name another leader (then he goes at the next try). After that he leaves and the alley is lost.
    private void TellPlayer(Hero wanderer, Departure departure)
    {
        bool startAlleyTime = departure.AlleyHour == Departure.NoAlley && HeroCleanupUtility.RunsPlayerAlley(wanderer);
        if (departure.IsAnnounced && !startAlleyTime) return;

        Departure told = departure.Announced();
        if (startAlleyTime)
            told = told.WithAlleyHour((int)(CampaignTime.Now + Campaign.Current.Models.AlleyModel.DestroyAlleyAfterDaysWhenLeaderIsDeath).ToHours);
        Departures[wanderer.StringId] = told.ToString();

        if (!departure.IsAnnounced)
            MBInformationManager.AddQuickInformation(Texts.LeavingSoonMessage(wanderer.Name), 0, null, null, VanillaIds.RelationSound);
        if (startAlleyTime) HeroCleanupUtility.NotifyAlleyWithoutLeader(wanderer);
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} has to wait before he leaves the player{(startAlleyTime ? $"; he gives up his alley at hour {told.AlleyHour} (now {CurrentHour})" : string.Empty)}.");
    }

    private static int CurrentHour => (int)CampaignTime.Now.ToHours;

    // On load: a departure whose hero is gone from the save.
    internal void DropLostDepartures()
    {
        if (Departures.Count == 0) return;
        List<string> ids = new(Departures.Keys);
        for (int i = 0; i < ids.Count; i++)
        {
            if (!PendingCleanup.Exists(h => h?.StringId == ids[i])) Departures.Remove(ids[i]);
        }
    }

    // Anything but the open map (its menus included).
    private static bool IsPlayerBusy() =>
        Mission.Current != null || GameStateManager.Current?.ActiveState is not MapState
        || Campaign.Current.ConversationManager.IsConversationInProgress;

    private Departure GetDeparture(Hero hero) =>
        Departures.TryGetValue(hero.StringId, out string record) ? Departure.Parse(record) : new Departure(string.Empty, LeaveReasons.Other, false);

    private static Clan? FindClan(string id) => id.Length == 0 ? null : Campaign.Current.CampaignObjectManager.Find<Clan>(id);
    #endregion

    // Repair, on load, hourly and right after a capture: a wanderer held prisoner without a clan crashes vanilla's AI (AiVisitSettlementBehavior.AiHourlyTick
    // reads the clan of every hero prisoner, 1.5.7). Older versions left departed prisoners so; he is freed and sent home.
    internal void RepairClanlessPrisoners()
    {
        bool found = false;
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (!h.IsWanderer || h.Clan != null || (!h.IsPrisoner && h.PartyBelongedToAsPrisoner == null)) continue;

            WipLog.Warn($"Repair: {h.Name} ({h.StringId}) is a prisoner without a clan (held by {h.PartyBelongedToAsPrisoner?.Name}); freeing him and sending him home.");
            if (!PendingCleanup.Contains(h)) PendingCleanup.Add(h);
            found = true;
        }
        if (found) ProcessPendingCleanup();
    }

    // A wanderer captured without a clan is freed on the next tick, before the next AI turn: never inside the capture event,
    // whose other listeners still expect a prisoner. The hourly repair retries when his captor is in the player's battle.
    internal void OnHeroPrisonerTaken(PartyBase captor, Hero prisoner)
    {
        if (prisoner != null && prisoner.IsWanderer && prisoner.Clan == null) _clanlessPrisonerTaken = true;
    }

    internal void OnTick(float dt)
    {
        if (_retryNextTick && !IsPlayerBusy())
        {
            _retryNextTick = false;
            ProcessPendingCleanup();
        }

        if (!_clanlessPrisonerTaken) return;
        _clanlessPrisonerTaken = false;
        try
        {
            RepairClanlessPrisoners();
        }
        catch (Exception e)
        {
            WipLog.Error("Error while freeing a wanderer captured without a clan", e);
        }
    }

    // Repair, on load and hourly: a wanderer who serves or served an AI clan, active but in no party, prison or settlement. Vanilla
    // moves a fugitive to a settlement but never an active hero, so he would stay nowhere for good (released after a battle while a
    // mod replaced vanilla's release). In a clan → a fugitive, as vanilla makes him; without one → sent home. Other mods' heroes
    // (never in service) are left alone. Not during the player's battle: its captured heroes are in that state until he decides.
    internal void RepairLimboWanderers()
    {
        if (MobileParty.MainParty?.MapEvent != null) return;

        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        if (records == null) return;

        _limbo.Clear();
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (IsInLimbo(h) && (ClanRules.IsHiredAiWanderer(h) || (h.Clan == null && records.GetHistory(h).Count > 0))
                && !BellumCompat.IsHostage(h))
                _limbo.Add(h);
        }

        for (int i = 0; i < _limbo.Count; i++)
        {
            Hero h = _limbo[i];
            WipLog.Warn($"Repair: {h.Name} ({h.StringId}, clan {h.Clan?.Name}) is active but in no party, prison or settlement; {(h.Clan == null ? "sending him home" : "making him a fugitive")}.");
            if (h.Clan != null)
            {
                MakeHeroFugitiveAction.Apply(h);
                continue;
            }

            records.RecordDeparture(h, null);
            records.EndService(h);
            if (!HeroCleanupUtility.CleanupHeroRoles(h) && !PendingCleanup.Contains(h)) PendingCleanup.Add(h);
        }
        _limbo.Clear();
    }

    internal static bool IsInLimbo(Hero hero) =>
        hero.IsWanderer && hero.IsActive && !hero.IsPlayerCompanion
        && hero.PartyBelongedTo == null && hero.PartyBelongedToAsPrisoner == null
        && hero.CurrentSettlement == null && hero.StayingInSettlement == null;
}
