using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Data;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI lords hire wanderers for a reason (party role gap or fighter), at most one per party visit and one per lord per season, paying the wanderer the game's own price | gate: managed AI clan below its companion limit, party below its share
internal class RecruitmentService
{
    private readonly PartyManagementService _partyManagement;
    private readonly EquipmentService _equipmentService;

    private sealed class Candidate
    {
        internal Hero Wanderer = null!;
        internal MobileParty Target = null!;
        internal int Order;
        internal int Group;
        internal bool ByRole;
        internal int RoleRank;
        internal int RoleGain;
        internal int CombatSkill;
        internal bool SameCulture;
    }

    // Candidate groups, best first.
    private const int GroupFirst = 0;
    private const int GroupSecond = 1;
    private const int GroupNone = 2;

    internal RecruitmentService(PartyManagementService partyManagement, EquipmentService equipmentService)
    {
        _partyManagement = partyManagement;
        _equipmentService = equipmentService;
    }

    // Wanderers already filtered to free, hireable ones. Returns the hired wanderer, or null.
    internal Hero? TryHire(Hero lord, MobileParty hiringParty, Settlement settlement, List<Hero> pool, List<Hero> villagePool)
    {
        Clan clan = lord.Clan;
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        if (records == null || records.HasHiredThisSeason(lord)) return null;
        if (ClanRules.CountWanderers(clan) >= clan.CompanionLimit) return null;

        List<Candidate> candidates = [];
        AddCandidates(candidates, pool, clan, hiringParty);
        AddCandidates(candidates, villagePool, clan, hiringParty);
        if (candidates.Count == 0) return null;

        candidates.Sort(CompareCandidates);
        for (int i = 0; i < candidates.Count; i++)
        {
            Candidate c = candidates[i];
            if (c.Group == GroupNone) break;
            if (HiringPrice.Refuses(c.Wanderer, lord)) continue;

            int price = HiringPrice.GetAiPrice(c.Wanderer, lord, hiringParty);
            if (!HiringPrice.CanAfford(lord, price)) continue;

            Hire(lord, clan, c, price, settlement, records);
            return c.Wanderer;
        }
        return null;
    }

    // PreferRoleWanderers on: role gap first, then fighters. Off: fighters first, then role gap. Neither = not hired.
    // The target party is found once per visit unless it depends on the wanderer (Best Relation).
    private void AddCandidates(List<Candidate> candidates, List<Hero> pool, Clan clan, MobileParty hiringParty)
    {
        bool rolesFirst = ModSettings.PreferRoleWanderers;
        bool perWanderer = !ModSettings.WanderersJoinInPerson && ModSettings.WhichParty == PartyMode.BestRelation;
        bool sharedResolved = false;
        MobileParty? shared = null;
        for (int i = 0; i < pool.Count; i++)
        {
            Hero w = pool[i];
            MobileParty? target;
            if (perWanderer) target = _partyManagement.FindTargetParty(w, clan, hiringParty);
            else
            {
                if (!sharedResolved)
                {
                    shared = _partyManagement.FindTargetParty(w, clan, hiringParty);
                    sharedResolved = true;
                }
                target = shared;
            }
            if (target == null) continue;

            int rank = HireReasons.RoleRank(w, target, out int gain);
            bool role = rank < RoleHireRanker.NoRole;
            bool fighter = HireReasons.IsFighter(w);
            bool byRole = rolesFirst ? role : !fighter && role;
            int group = !role && !fighter ? GroupNone
                : rolesFirst ? (role ? GroupFirst : GroupSecond)
                : (fighter ? GroupFirst : GroupSecond);

            candidates.Add(new Candidate
            {
                Wanderer = w,
                Target = target,
                Order = candidates.Count,
                Group = group,
                ByRole = byRole,
                RoleRank = rank,
                RoleGain = gain,
                CombatSkill = HireReasons.BestCombatSkill(w),
                SameCulture = w.Culture == clan.Culture,
            });
        }
    }

    // Role candidates: role order, then the bigger gain, then own culture. Fighters: own culture, then the best combat skill.
    // Ties keep the settlement order.
    private static int CompareCandidates(Candidate a, Candidate b)
    {
        if (a.Group != b.Group) return a.Group.CompareTo(b.Group);
        int result;
        if (a.ByRole && b.ByRole)
        {
            result = a.RoleRank.CompareTo(b.RoleRank);
            if (result != 0) return result;
            result = b.RoleGain.CompareTo(a.RoleGain);
            if (result != 0) return result;
            result = b.SameCulture.CompareTo(a.SameCulture);
            if (result != 0) return result;
        }
        else
        {
            result = b.SameCulture.CompareTo(a.SameCulture);
            if (result != 0) return result;
            result = b.CombatSkill.CompareTo(a.CombatSkill);
            if (result != 0) return result;
        }
        return a.Order.CompareTo(b.Order);
    }

    private void Hire(Hero lord, Clan clan, Candidate c, int price, Settlement settlement, ServiceRecordsBehavior records)
    {
        Hero wanderer = c.Wanderer;
        GiveGoldAction.ApplyBetweenCharacters(lord, wanderer, price);
        _partyManagement.JoinParty(wanderer, clan, c.Target);
        records.StartContract(wanderer, lord);
        records.MarkHired(lord);

        if (ModSettings.TroopKit)
            _equipmentService.GiveTroopKit(wanderer, clan);

        if (ModSettings.ShowHireDepartureMessages)
            InformationManager.DisplayMessage(new InformationMessage(
                Texts.RecruitMessage(lord.Name, wanderer.Name, settlement != null ? settlement.Name : Texts.UnknownLocation).ToString()));

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"{lord.Name} hired {wanderer.Name} for {price} gold ({(c.ByRole ? "role gap" : "fighter")}) into {c.Target.Name}.");
    }
}
