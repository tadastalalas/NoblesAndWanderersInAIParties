using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Wanderer contracts: seasonal reviews (unpaid wages, clan over its companion limit), summer renewals (paid again by the leader of the clan party he rides with, else the clan leader, when the wanderer still has a reason and the payer can afford him), wanderers of minor factions and destroyed clans go home (a prisoner once he is free); no random or relation-based firing; repairs saves with a wanderer held prisoner without a clan | gate: managed AI clans (player companions keep vanilla rules)
internal class ContractService
{
    private readonly PromotionService _promotionService;

    internal List<Hero> PendingCleanup { get; set; } = [];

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
                    if (summer) SendAllHome(clan, records);
                    continue;
                }

                DepartForUnpaidWages(clan, records);
                if (summer)
                {
                    RenewContracts(clan, records);
                    _promotionService.ReviewPromotion(clan);
                }
                TrimOverLimit(clan, records);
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

        for (int i = 0; i < leaving.Count; i++)
            Depart(leaving[i], clan, records);
    }

    // Expired contracts: renewed and paid again when the wanderer holds a party role or is a fighter, the lord he serves now
    // (leader of the clan party he rides with; the clan leader when he rides in none) can afford him under the gold-share rule
    // and he doesn't refuse; otherwise he goes home. No fallback to the clan leader when the party leader can't pay.
    private void RenewContracts(Clan clan, ServiceRecordsBehavior records)
    {
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            records.EnsureContract(w);
            if (!records.IsContractExpired(w)) continue;

            Hero? payer = ServiceRecordsBehavior.GetServedLord(w) ?? clan.Leader;
            if (payer == null) continue;

            bool reason = HireReasons.HoldsPartyRole(w) || HireReasons.IsFighter(w);
            int price = HiringPrice.GetAiPrice(w, payer, payer.PartyBelongedTo ?? w.PartyBelongedTo);
            if (reason && !HiringPrice.Refuses(w, payer) && HiringPrice.CanAfford(payer, price))
            {
                GiveGoldAction.ApplyBetweenCharacters(payer, w, price);
                records.RenewContract(w);
                if (WipLog.IsDebugEnabled) WipLog.Debug($"{payer.Name} renewed the contract of {w.Name} for {price} gold.");
                continue;
            }

            if (WipLog.IsDebugEnabled) WipLog.Debug($"Contract of {w.Name} with {clan.Name} not renewed (reason {reason}, price {price}, payer gold {payer.Gold}).");
            Depart(w, clan, records);
        }
    }

    // A clan over its companion limit (e.g. a new leader without the perks) lets its lowest-merit wanderer go, one per review.
    private void TrimOverLimit(Clan clan, ServiceRecordsBehavior records)
    {
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        if (wanderers.Count <= clan.CompanionLimit) return;

        Hero? worst = PromotionService.FindLowestMerit(wanderers);
        if (worst != null) Depart(worst, clan, records);
    }

    private void SendAllHome(Clan clan, ServiceRecordsBehavior records)
    {
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
            Depart(wanderers[i], clan, records);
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

            records.RecordDeparture(w, clan);
            records.EndService(w);
            if (HeroCleanupUtility.CleanupHeroRoles(w))
            {
                PendingCleanup.Remove(w);
                continue;
            }

            w.CompanionOf = null; // never a prisoner here (freed above)
            if (!PendingCleanup.Contains(w)) PendingCleanup.Add(w);
        }
    }

    // Never moves a hero during a battle or siege, nor a prisoner: he is retried hourly. One already waiting there doesn't leave twice.
    private void Depart(Hero wanderer, Clan clan, ServiceRecordsBehavior records)
    {
        if (PendingCleanup.Contains(wanderer)) return;

        records.RecordDeparture(wanderer, clan);
        records.EndService(wanderer);
        if (!HeroCleanupUtility.CleanupHeroRoles(wanderer))
            PendingCleanup.Add(wanderer);

        if (ModSettings.ShowHireDepartureMessages)
            InformationManager.DisplayMessage(new InformationMessage(Texts.DepartureMessage(wanderer.Name, clan.Name).ToString()));
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} left {clan.Name}.");
    }

    // A wanderer who left and waits to be sent home: no longer reviewed, counted or hired again by his clan.
    internal bool IsLeaving(Hero hero) => PendingCleanup.Contains(hero);

    // Hourly. A prisoner waits until he is free; one already left without a clan (older versions) is freed here.
    internal void ProcessPendingCleanup()
    {
        for (int i = PendingCleanup.Count - 1; i >= 0; i--)
        {
            Hero wanderer = PendingCleanup[i];
            if (wanderer == null || !wanderer.IsAlive)
            {
                PendingCleanup.RemoveAt(i);
                continue;
            }
            if (wanderer.Clan == null) HeroCleanupUtility.TryReleasePrisoner(wanderer);
            if (HeroCleanupUtility.CleanupHeroRoles(wanderer)) PendingCleanup.RemoveAt(i);
        }
    }

    // Save repair, on load and daily: a wanderer held prisoner without a clan crashes vanilla's AI (AiVisitSettlementBehavior.AiHourlyTick
    // reads the clan of every hero prisoner, 1.4.8 and 1.5.7). Older versions left departed prisoners so; he is freed and sent home.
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
}
