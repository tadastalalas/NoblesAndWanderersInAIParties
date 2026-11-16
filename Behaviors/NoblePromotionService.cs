using System;
using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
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

// WIP-FEATURE: AI clan nobles ride in clan parties; wanderers get promoted to nobles, fired, or save a dying clan | gate: setting:NoblesParty (nobles) / always (promotion, firing, clan rescue: setting:SaveClan)
internal class NoblePromotionService
{
    private readonly PartyManagementService _partyManagement;
    private readonly EquipmentService _equipmentService;

    internal List<Hero> PendingCleanup { get; set; } = [];

    public NoblePromotionService(PartyManagementService partyManagement, EquipmentService equipmentService)
    {
        _partyManagement = partyManagement;
        _equipmentService = equipmentService;
    }

    public void ProcessNoblesInParties(Clan clan)
    {
        if (!ModSettings.NoblesParty)
            return;

        int partyLimit = Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier);
        int partyCount = clan.WarPartyComponents.Count;

        if (partyCount > 0)
        {
            RemoveIneligibleNoblesFromParties(clan);
            EnforceNoblesMaxPerParty(clan);
            ReleaseNoblesToLeadParties(clan, partyLimit, partyCount);
        }

        if (!ModSettings.NoblesJoinInPerson && (partyCount >= partyLimit || ModSettings.NoblesPartyLimit))
            AssignNoblesToParties(clan, partyLimit, partyCount);
    }

    private void RemoveIneligibleNoblesFromParties(Clan clan)
    {
        List<Hero> ineligibleNobles = [];
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (h.IsActive
                && h.IsAlive
                && h.GovernorOf == null
                && !h.IsClanLeader
                && !h.IsPartyLeader
                && h.PartyBelongedTo != null
                && h.PartyBelongedToAsPrisoner == null
                && h.Age > Campaign.Current.Models.AgeModel.HeroComesOfAge
                && h.CharacterObject.Occupation == Occupation.Lord
                && !EligibilityChecker.IsEligibleNoble(h))
                ineligibleNobles.Add(h);
        }

        for (int i = 0; i < ineligibleNobles.Count; i++)
            RemoveNobleFromParty(ineligibleNobles[i]);
    }

    // NoblesMaxPerParty was only checked at join time; promotions and lowered settings could exceed it.
    private void EnforceNoblesMaxPerParty(Clan clan)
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
                if (c.IsHero && c.HeroObject != party.LeaderHero && IsRider(c.HeroObject))
                    riders.Add(c.HeroObject);
            }
            riders.Sort(VanillaScores.ByCommandScoreDesc);

            for (int j = riders.Count - 1; j >= 0 && excess > 0; j--, excess--)
                RemoveNobleFromParty(riders[j]);
        }
    }

    private void AssignNoblesToParties(Clan clan, int partyLimit, int partyCount)
    {
        List<Hero> nobles = GetJoinableNobles(clan, partyLimit, partyCount);
        for (int i = 0; i < nobles.Count; i++)
        {
            Hero noble = nobles[i];
            if (MBRandom.RandomFloat >= ModSettings.NoblesPartyChance) continue;
            if (IsOnlyNobleInSettlement(noble)) continue;
            _partyManagement.AssignWandererToParty(noble, noble.Clan);
        }
    }

    // In person: idle nobles and party-less hired wanderers of the clan join a clan party entering their settlement.
    public void JoinPartyOnEntry(MobileParty party, Settlement settlement)
    {
        Clan clan = party?.LeaderHero?.Clan;
        if (clan == null || settlement == null) return;

        if (ModSettings.WanderersJoinInPerson)
        {
            List<Hero> wanderers = [];
            foreach (Hero h in settlement.HeroesWithoutParty)
                if (h != null && h.IsWanderer && h.CompanionOf == clan && h.HeroState == Hero.CharacterStates.Active
                    && EligibilityChecker.IsEligibleWanderer(h, clan))
                    wanderers.Add(h);
            for (int i = 0; i < wanderers.Count; i++)
                _partyManagement.AssignWandererToParty(wanderers[i], clan, party);
        }

        if (!ModSettings.NoblesParty || !ModSettings.NoblesJoinInPerson) return;
        int partyLimit = Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier);
        int partyCount = clan.WarPartyComponents.Count;
        if (partyCount < partyLimit && !ModSettings.NoblesPartyLimit) return;

        List<Hero> nobles = GetJoinableNobles(clan, partyLimit, partyCount);
        for (int i = 0; i < nobles.Count; i++)
        {
            Hero noble = nobles[i];
            if (noble.CurrentSettlement != settlement) continue;
            if (MBRandom.RandomFloat >= ModSettings.NoblesVisitJoinChance) continue;
            if (IsOnlyNobleInSettlement(noble)) continue;
            _partyManagement.AssignWandererToParty(noble, clan, party);
        }
    }

    // Free eligible nobles, minus lords vanilla will give their own party next tick. Best commander first.
    private List<Hero> GetJoinableNobles(Clan clan, int partyLimit, int partyCount)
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
            if (IsFreeLord(h) && !h.IsClanLeader && h.GovernorOf == null
                && !reserved.Contains(h) && EligibilityChecker.IsEligibleNoble(h))
                nobles.Add(h);
        }
        nobles.Sort(VanillaScores.ByCommandScoreDesc);
        return nobles;
    }

    private bool IsOnlyNobleInSettlement(Hero noble)
    {
        Settlement settlement = noble.CurrentSettlement;

        if (settlement == null)
            return false;

        if (!settlement.IsTown && !settlement.IsCastle)
            return false;

        foreach (Hero h in settlement.HeroesWithoutParty)
        {
            if (h != noble
                && h.Clan == noble.Clan
                && h.IsAlive
                && h.IsLord
                && h.CharacterObject.Occupation == Occupation.Lord
                && h.GovernorOf == null)
                return false;
        }

        return true;
    }

    public void ProcessWandererPromotions(Clan clan)
    {
        // Same count as the hire cap in RecruitmentService: every living companion, prisoners included.
        MBReadOnlyList<Hero> companions = clan.Companions;
        List<Hero> wanderers = [];
        int current = 0;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (!h.IsAlive || !h.IsWanderer) continue;
            current++;
            if (h.HeroState == Hero.CharacterStates.Active) wanderers.Add(h);
        }

        if (wanderers.Count == 0)
            return;

        int maxWanderers = ModSettings.MaxWanderersClan + (clan.Tier * ModSettings.MaxWanderersClanTier);
        int excessWanderers = current - maxWanderers;

        int noblesCount = 0;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (!h.IsChild && h.IsAlive && h.IsLord) noblesCount++;
        }
        int noblesLimit = ModSettings.NoblesPerClan + (ModSettings.NoblesPerClanTier * clan.Tier);

        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero wanderer = wanderers[i];
            if (excessWanderers > 0)
            {
                if (FireWanderer(wanderer, clan))
                    excessWanderers--;
                continue;
            }

            if (ShouldPromoteToNoble(noblesCount, noblesLimit)
                && (!ModSettings.PromoteSameCulture || wanderer.Culture == clan.Culture))
            {
                PromoteWandererToNoble(wanderer);
                noblesCount++;
                continue;
            }

            if (ShouldFireWanderer(wanderer))
            {
                FireWanderer(wanderer, clan);
                continue;
            }

            TryRejoinParty(wanderer);
        }

        if (WipLog.IsDebugEnabled)
        {
            int living = 0;
            MBReadOnlyList<Hero> after = clan.Companions;
            for (int i = 0; i < after.Count; i++)
            {
                Hero h = after[i];
                if (h.IsWanderer && h.IsAlive) living++;
            }
            WipLog.Debug($"Wanderers in clan {clan.Name}: {living}");
        }
    }

    private bool FireWanderer(Hero wanderer, Clan clan)
    {
        string wandererName = wanderer?.Name?.ToString();
        string clanName = clan?.Name?.ToString();
        if (!HeroCleanupUtility.CleanupHeroRoles(wanderer))
            return false;

        if (ModSettings.ShowFiringMessages
            && !string.IsNullOrEmpty(wandererName)
            && !string.IsNullOrEmpty(clanName))
        {
            InformationManager.DisplayMessage(new InformationMessage(Texts.FiringMessage(clanName, wandererName).ToString()));
        }
        return true;
    }

    private bool ShouldPromoteToNoble(int currentNobles, int nobleLimit) =>
        MBRandom.RandomFloat < ModSettings.PromotionChance && currentNobles < nobleLimit;

    private void PromoteWandererToNoble(Hero wanderer)
    {
        Clan clan = wanderer.Clan;
        wanderer.CompanionOf = null;
        wanderer.Clan = clan;

        if (ModSettings.ChangeName)
            wanderer.SetName(wanderer.FirstName, wanderer.FirstName);

        wanderer.SetNewOccupation(Occupation.Lord);
        _equipmentService.GiveNobleKit(wanderer);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} promoted to noble in {wanderer.Clan.Name}.");
    }

    private bool ShouldFireWanderer(Hero wanderer) =>
        (MBRandom.RandomFloat < ModSettings.FiringChance
         || !EligibilityChecker.IsEligibleWanderer(wanderer, wanderer.Clan))
        && EligibilityChecker.CanTransferHero(wanderer);

    private void TryRejoinParty(Hero wanderer)
    {
        if (ModSettings.WanderersJoinInPerson) return;

        if (wanderer.PartyBelongedTo != null)
            return;

        if (wanderer.HeroState != Hero.CharacterStates.Active)
            return;

        if (!wanderer.IsWanderer || !EligibilityChecker.IsEligibleWanderer(wanderer, wanderer.Clan))
            return;

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Checking rejoining for {wanderer.Name}");

        _partyManagement.AssignWandererToParty(wanderer, wanderer.Clan);
    }

    public void OnBeforeHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification)
    {
        if (victim == null || !victim.IsLord)
            return;

        Clan clan = victim.Clan;

        if (clan == null || clan == Clan.PlayerClan || clan.Leader != victim)
            return;

        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (victim != h && h.IsAlive && h.IsLord && !h.IsWanderer && !h.IsChild
                && h.DeathMark == KillCharacterAction.KillCharacterActionDetail.None)
                return;
        }

        List<Hero> wanderers = [];
        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (h.IsWanderer && h.IsAlive && h.DeathMark == KillCharacterAction.KillCharacterActionDetail.None)
                wanderers.Add(h);
        }

        if (wanderers.Count == 0)
            return;

        if (ModSettings.SaveClan)
            ElevateBestWandererToClanLeader(wanderers, clan);
        else
            for (int i = 0; i < wanderers.Count; i++)
                if (!PendingCleanup.Contains(wanderers[i]))
                    PendingCleanup.Add(wanderers[i]);
    }

    public void ProcessPendingCleanup()
    {
        for (int i = PendingCleanup.Count - 1; i >= 0; i--)
        {
            Hero wanderer = PendingCleanup[i];
            if (wanderer == null || !wanderer.IsAlive || HeroCleanupUtility.CleanupHeroRoles(wanderer))
                PendingCleanup.RemoveAt(i);
        }
    }

    // Same culture first (when PromoteSameCulture is on), then highest level; ties keep list order.
    private void ElevateBestWandererToClanLeader(List<Hero> wanderers, Clan clan)
    {
        bool preferCulture = ModSettings.PromoteSameCulture;
        Hero bestWanderer = wanderers[0];
        bool bestCulture = preferCulture && bestWanderer.Culture == clan.Culture;
        for (int i = 1; i < wanderers.Count; i++)
        {
            Hero h = wanderers[i];
            bool culture = preferCulture && h.Culture == clan.Culture;
            if ((culture && !bestCulture) || (culture == bestCulture && h.Level > bestWanderer.Level))
            {
                bestWanderer = h;
                bestCulture = culture;
            }
        }

        bestWanderer.CompanionOf = null;
        bestWanderer.Clan = clan;

        if (ModSettings.ChangeName)
            bestWanderer.SetName(bestWanderer.FirstName, bestWanderer.FirstName);

        bestWanderer.SetNewOccupation(Occupation.Lord);
        _equipmentService.GiveNobleKit(bestWanderer);
        clan.SetLeader(bestWanderer);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"{bestWanderer.Name} elevated to lead {clan.Name}.");
    }

    private void RemoveNobleFromParty(Hero noble)
    {
        MobileParty party = noble.PartyBelongedTo;
        if (party == null || !party.IsActive) return;
        if (party.LeaderHero == noble) return;
        if (party.MapEvent != null || party.SiegeEvent != null) return;

        Settlement destination = SafeFief(noble.HomeSettlement, noble)
                                 ?? SafeFief(noble.Clan?.HomeSettlement, noble)
                                 ?? SettlementHelper.FindNearestSettlementToMobileParty(party, MobileParty.NavigationType.All,
                                     s => s.IsTown && s.MapFaction == noble.MapFaction && !s.IsUnderSiege)
                                 ?? SettlementHelper.FindNearestSettlementToMobileParty(party, MobileParty.NavigationType.All,
                                     s => s.IsTown && !s.IsUnderSiege && !s.MapFaction.IsAtWarWith(noble.MapFaction));

        party.MemberRoster.RemoveTroop(noble.CharacterObject);
        if (destination != null)
            EnterSettlementAction.ApplyForCharacterOnly(noble, destination);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"{noble.Name} removed from {party.Name} and sent to {destination?.Name}.");
    }

    // Vanilla HeroSpawnCampaignBehavior only hands parties to lords with PartyBelongedTo == null,
    // so riders are released while the clan is BELOW its party limit. Vanilla spawns next daily tick.
    private void ReleaseNoblesToLeadParties(Clan clan, int partyLimit, int partyCount)
    {
        LeaveMode mode = ModSettings.NoblesPartyLeave;
        if (mode == LeaveMode.Never) return;

        float clanScore = VanillaScores.ClanPartyScore(clan);
        List<Hero> riders = GetSpawnableRiders(clan, clanScore);
        if (riders.Count == 0) return;

        int slots = partyLimit - partyCount;
        if (slots <= 0) return;

        if (mode == LeaveMode.Always)
        {
            for (int i = 0; i < riders.Count && slots > 0; i++)
            {
                if (MBRandom.RandomFloat >= ModSettings.NoblesPartyLeaveChance) continue;
                RemoveNobleFromParty(riders[i]);
                slots--;
            }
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
                if (MBRandom.RandomFloat < ModSettings.NoblesPartyLeaveChance)
                    RemoveNobleFromParty(riders[ri]);
                ri++;
            }
            else fi++;

            slots--;
        }
    }

    private List<Hero> GetSpawnableRiders(Clan clan, float clanScore)
    {
        List<Hero> result = [];
        float consider = ModSettings.NoblesPartyLeaveConsider;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (!IsRider(h)) continue;
            MobileParty p = h.PartyBelongedTo;
            if (consider * p.Party.PartySizeLimit > p.MemberRoster.TotalManCount) continue;
            if (VanillaScores.CanSpawnParty(h, clanScore)) result.Add(h);
        }
        result.Sort(VanillaScores.ByCommandScoreDesc);
        return result;
    }

    // Same filter as vanilla GetBestAvailableCommander (governors and clan leader included).
    private static List<Hero> GetFreeCommanders(Clan clan, float clanScore)
    {
        List<Hero> result = [];
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (IsFreeLord(h) && VanillaScores.CanSpawnParty(h, clanScore)) result.Add(h);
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

    private static Settlement SafeFief(Settlement s, Hero h) =>
        s != null && s.IsFortification && !s.IsUnderSiege && s.MapFaction == h.MapFaction ? s : null;
}
