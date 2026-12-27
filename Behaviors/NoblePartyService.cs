using System;
using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Data;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI clan nobles ride in clan parties when they fill a party role or are fighters; they leave when they no longer do or the clan needs a party leader. Clan leader, governors, first heir, pregnant heroes, hostages and children are never moved; one adult lord stays home | gate: setting:NoblesParty
// WIP-FEATURE: While an AI clan has an open party slot no lord can take, its best hired wanderers stay free for it; the best idle rider is called out of his party when none is free | gate: setting:WandererPartyLeaders
internal class NoblePartyService
{
    private readonly PartyManagementService _partyManagement;

    public NoblePartyService(PartyManagementService partyManagement)
    {
        _partyManagement = partyManagement;
    }

    public void ProcessNoblesInParties(Clan clan)
    {
        if (!ModSettings.NoblesParty)
            return;

        int partyLimit = Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier);
        int partyCount = clan.WarPartyComponents.Count;
        NobleProtection protection = new(clan);

        if (partyCount > 0)
        {
            RemoveRidersWithoutReason(clan, protection);
            EnforceNoblesMaxPerParty(clan, protection);
            ReleaseNoblesToLeadParties(clan, partyLimit, partyCount, protection);
        }

        if (!ModSettings.NoblesJoinInPerson && (partyCount >= partyLimit || ModSettings.NoblesPartyLimit))
            AssignNoblesToParties(clan, partyLimit, partyCount, protection);
    }

    // Runs after the nobles: riding lords are released first. Vanilla gives the party on a later daily tick (HeroSpawnCampaignBehaviorPatch).
    public void KeepWanderersReady(Clan clan)
    {
        int slots = CountSlotsForWanderers(clan, out float clanScore);
        if (slots <= 0) return;

        int missing = slots - GetReadyWanderers(clan, slots, clanScore).Count;
        if (missing <= 0) return;

        List<Hero> riders = [];
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (EligibilityChecker.IsIdleRider(h, clan) && VanillaScores.CanSpawnParty(h, clanScore) && WandererLeaders.CanBeChosenAsLeader(h))
                riders.Add(h);
        }
        riders.Sort(VanillaScores.ByCommandScoreDesc);

        for (int i = 0; i < riders.Count && missing > 0; i++, missing--)
            RemoveNobleFromParty(riders[i]);
    }

    // Free wanderers who wait for a new party and so join none. Empty when lords can fill every open slot.
    public static List<Hero> GetReadyWanderers(Clan clan)
    {
        int slots = CountSlotsForWanderers(clan, out float clanScore);
        return slots > 0 ? GetReadyWanderers(clan, slots, clanScore) : [];
    }

    private static List<Hero> GetReadyWanderers(Clan clan, int slots, float clanScore)
    {
        List<Hero> result = [];
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (h.PartyBelongedTo == null && VanillaScores.CanSpawnParty(h, clanScore) && WandererLeaders.CanBeChosenAsLeader(h))
                result.Add(h);
        }
        result.Sort(VanillaScores.ByCommandScoreDesc);
        if (result.Count > slots) result.RemoveRange(slots, result.Count - slots);
        return result;
    }

    // Open party slots of the clan minus the lords who can take one.
    private static int CountSlotsForWanderers(Clan clan, out float clanScore)
    {
        clanScore = 0f;
        if (!ModSettings.WandererPartyLeaders) return 0;

        int slots = Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier) - clan.WarPartyComponents.Count;
        if (slots <= 0) return 0;

        clanScore = VanillaScores.ClanPartyScore(clan);
        return slots - GetFreeCommanders(clan, clanScore).Count;
    }

    // Someone better now holds his role and he is no fighter: he goes home.
    private void RemoveRidersWithoutReason(Clan clan, NobleProtection protection)
    {
        List<Hero> leaving = [];
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (IsRider(h) && !protection.IsProtected(h) && !HireReasons.HasReasonToStay(h))
                leaving.Add(h);
        }

        for (int i = 0; i < leaving.Count; i++)
            RemoveNobleFromParty(leaving[i]);
    }

    // NoblesMaxPerParty was only checked at join time; promotions and lowered settings could exceed it.
    private void EnforceNoblesMaxPerParty(Clan clan, NobleProtection protection)
    {
        int max = ModSettings.NoblesMaxPerParty;
        if (max <= 0) return;

        MBReadOnlyList<WarPartyComponent> parties = clan.WarPartyComponents;
        for (int i = 0; i < parties.Count; i++)
        {
            MobileParty party = parties[i].MobileParty;
            if (party == null || !party.IsActive) continue;

            int excess = PartyManagementService.CountNonLeaderNobles(party) - max;
            if (excess <= 0) continue;

            List<Hero> riders = [];
            TroopRoster roster = party.MemberRoster;
            for (int j = 0; j < roster.Count; j++)
            {
                CharacterObject c = roster.GetCharacterAtIndex(j);
                if (c.IsHero && c.HeroObject != party.LeaderHero && IsRider(c.HeroObject) && !protection.IsProtected(c.HeroObject))
                    riders.Add(c.HeroObject);
            }
            riders.Sort(VanillaScores.ByCommandScoreDesc);

            for (int j = riders.Count - 1; j >= 0 && excess > 0; j--, excess--)
                RemoveNobleFromParty(riders[j]);
        }
    }

    private void AssignNoblesToParties(Clan clan, int partyLimit, int partyCount, NobleProtection protection)
    {
        List<Hero> nobles = GetJoinableNobles(clan, partyLimit, partyCount, protection);
        int atHome = CountLordsAtHome(clan);
        for (int i = 0; i < nobles.Count && atHome > 1; i++)
        {
            Hero noble = nobles[i];
            MobileParty? target = _partyManagement.FindTargetParty(noble, clan, null);
            if (target == null || !HasReasonToJoin(noble, target)) continue;
            _partyManagement.JoinParty(noble, clan, target);
            atHome--;
        }
    }

    // In person: idle nobles and party-less hired wanderers of the clan join a clan party entering their settlement.
    public void JoinPartyOnEntry(MobileParty party, Settlement settlement)
    {
        Clan? clan = party?.LeaderHero?.Clan;
        if (party == null || clan == null || settlement == null) return;

        if (ModSettings.WanderersJoinInPerson)
        {
            List<Hero> wanderers = [];
            foreach (Hero h in settlement.HeroesWithoutParty)
                if (h != null && h.IsWanderer && h.CompanionOf == clan && h.HeroState == Hero.CharacterStates.Active
                    && EligibilityChecker.CanRideInParty(h) && !GovernorRules.IsOnDuty(h) && !GovernorRules.IsWantedAsGovernor(h))
                    wanderers.Add(h);
            List<Hero> ready = wanderers.Count > 0 ? GetReadyWanderers(clan) : [];
            for (int i = 0; i < wanderers.Count; i++)
            {
                if (!ready.Contains(wanderers[i])) _partyManagement.AssignWandererToParty(wanderers[i], clan, party);
            }
        }

        if (!ModSettings.NoblesParty || !ModSettings.NoblesJoinInPerson) return;
        int partyLimit = Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier);
        int partyCount = clan.WarPartyComponents.Count;
        if (partyCount < partyLimit && !ModSettings.NoblesPartyLimit) return;

        NobleProtection protection = new(clan);
        List<Hero> nobles = GetJoinableNobles(clan, partyLimit, partyCount, protection);
        int atHome = CountLordsAtHome(clan);
        for (int i = 0; i < nobles.Count && atHome > 1; i++)
        {
            Hero noble = nobles[i];
            if (noble.CurrentSettlement != settlement) continue;
            MobileParty? target = _partyManagement.FindTargetParty(noble, clan, party);
            if (target == null || !HasReasonToJoin(noble, target)) continue;
            _partyManagement.JoinParty(noble, clan, target);
            atHome--;
        }
    }

    private static bool HasReasonToJoin(Hero noble, MobileParty party) =>
        HireReasons.IsRidingFighter(noble) || HireReasons.FillsRoleGap(noble, party);

    // Adult lords of the clan not in a party and not prisoners. At least one of them always stays home.
    private static int CountLordsAtHome(Clan clan)
    {
        int count = 0;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            if (IsFreeLord(heroes[i])) count++;
        }
        return count;
    }

    // Free eligible nobles, minus lords vanilla will give their own party next tick and those an empty fief needs. Best commander first.
    private List<Hero> GetJoinableNobles(Clan clan, int partyLimit, int partyCount, NobleProtection protection)
    {
        List<Hero> reserved = GetFreeCommanders(clan, VanillaScores.ClanPartyScore(clan));
        int reservedCount = Math.Max(0, Math.Min(partyLimit - partyCount, reserved.Count));
        if (reservedCount < reserved.Count)
            reserved.RemoveRange(reservedCount, reserved.Count - reservedCount);

        List<Hero> nobles = [];
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (IsFreeLord(h) && !reserved.Contains(h) && !protection.IsProtected(h) && !GovernorRules.IsWantedAsGovernor(h))
                nobles.Add(h);
        }
        nobles.Sort(VanillaScores.ByCommandScoreDesc);
        return nobles;
    }

    private void RemoveNobleFromParty(Hero noble)
    {
        MobileParty party = noble.PartyBelongedTo;
        if (party == null || !party.IsActive) return;
        if (party.LeaderHero == noble) return;
        if (party.MapEvent != null || party.SiegeEvent != null) return;

        Settlement? destination = SafeFief(noble.HomeSettlement, noble)
                                 ?? SafeFief(noble.Clan?.HomeSettlement, noble)
                                 ?? SettlementHelper.FindNearestSettlementToMobileParty(party, MobileParty.NavigationType.All,
                                     s => s.IsTown && s.MapFaction == noble.MapFaction && !s.IsUnderSiege)
                                 ?? SettlementHelper.FindNearestSettlementToMobileParty(party, MobileParty.NavigationType.All,
                                     s => s.IsTown && !s.IsUnderSiege && !s.MapFaction.IsAtWarWith(noble.MapFaction));

        if (destination == null && noble.IsWanderer) return; // vanilla never moves an active wanderer out of nowhere

        party.MemberRoster.RemoveTroop(noble.CharacterObject);
        if (destination != null)
            EnterSettlementAction.ApplyForCharacterOnly(noble, destination);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"{noble.Name} removed from {party.Name} and sent to {destination?.Name}.");
    }

    // Vanilla HeroSpawnCampaignBehavior only hands parties to lords with PartyBelongedTo == null,
    // so riders are released while the clan is BELOW its party limit. Vanilla spawns next daily tick.
    private void ReleaseNoblesToLeadParties(Clan clan, int partyLimit, int partyCount, NobleProtection protection)
    {
        LeaveMode mode = ModSettings.NoblesPartyLeave;
        if (mode == LeaveMode.Never) return;

        int slots = partyLimit - partyCount;
        if (slots <= 0) return;

        float clanScore = VanillaScores.ClanPartyScore(clan);
        List<Hero> riders = GetSpawnableRiders(clan, clanScore, protection);
        if (riders.Count == 0) return;

        if (mode == LeaveMode.Always)
        {
            for (int i = 0; i < riders.Count && slots > 0; i++, slots--)
                RemoveNobleFromParty(riders[i]);
            return;
        }

        // Walk the open slots: free nobles fill them first (NoFreeNobles), or whoever scores higher (NoFreeNoblesOrBetterCandidate).
        List<Hero> free = GetFreeCommanders(clan, clanScore);
        int fi = 0, ri = 0;
        while (slots > 0 && (fi < free.Count || ri < riders.Count))
        {
            bool takeRider = ri < riders.Count
                && (fi >= free.Count
                    || (mode == LeaveMode.NoFreeNoblesOrBetterCandidate
                        && VanillaScores.HeroPartyCommandScore(riders[ri]) > VanillaScores.HeroPartyCommandScore(free[fi])));

            if (takeRider)
            {
                RemoveNobleFromParty(riders[ri]);
                ri++;
            }
            else fi++;

            slots--;
        }
    }

    private List<Hero> GetSpawnableRiders(Clan clan, float clanScore, NobleProtection protection)
    {
        List<Hero> result = [];
        float consider = ModSettings.NoblesPartyLeaveConsider;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (!IsRider(h) || protection.IsProtected(h)) continue;
            MobileParty p = h.PartyBelongedTo;
            if (consider * p.Party.PartySizeLimit > p.MemberRoster.TotalManCount) continue;
            if (VanillaScores.CanSpawnParty(h, clanScore)) result.Add(h);
        }
        result.Sort(VanillaScores.ByCommandScoreDesc);
        return result;
    }

    // Same filter as vanilla GetBestAvailableCommander with HeroSpawnCampaignBehaviorPatch (clan leader and replaceable governors included).
    private static List<Hero> GetFreeCommanders(Clan clan, float clanScore)
    {
        List<Hero> result = [];
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (IsFreeLord(h) && VanillaScores.CanSpawnParty(h, clanScore) && !GovernorRules.IsNeededInFief(h)) result.Add(h);
        }
        result.Sort(VanillaScores.ByCommandScoreDesc);
        return result;
    }

    private static bool IsFreeLord(Hero h) =>
        h.IsActive && h.IsAlive
        && h.PartyBelongedTo == null && h.PartyBelongedToAsPrisoner == null
        && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge
        && h.CharacterObject.Occupation == Occupation.Lord;

    private static bool IsRider(Hero h) =>
        h.IsActive && h.IsAlive && h.GovernorOf == null && !h.IsClanLeader && !h.IsPartyLeader
        && h.PartyBelongedTo != null && h.PartyBelongedToAsPrisoner == null
        && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge
        && h.CharacterObject.Occupation == Occupation.Lord;

    private static Settlement? SafeFief(Settlement? s, Hero h) =>
        s != null && s.IsFortification && !s.IsUnderSiege && s.MapFaction == h.MapFaction ? s : null;
}
