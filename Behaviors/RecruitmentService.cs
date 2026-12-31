using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Data;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI lords hire wanderers for a reason (party role gap, governor of an empty fief or fighter), at most one (or a married couple) per party visit and one per lord per season, paying the wanderer the game's own price | gate: managed AI clan below its companion limit, party below its share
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

        internal bool FillsRole => RoleRank < RoleHireRanker.NoRole;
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
        int slots = clan.CompanionLimit - ClanRules.CountWanderers(clan);
        if (slots <= 0) return null;

        List<Candidate> candidates = [];
        AddCandidates(candidates, pool, clan, hiringParty);
        AddCandidates(candidates, villagePool, clan, hiringParty);
        candidates.Sort(CompareCandidates);

        // A governor is hired before the first candidate who fills no party role.
        bool governorTried = false;
        for (int i = 0; i < candidates.Count; i++)
        {
            Candidate c = candidates[i];
            if (!c.FillsRole && !governorTried)
            {
                governorTried = true;
                Hero? governor = TryHireGovernor(lord, clan, hiringParty, settlement, pool, villagePool, slots, records);
                if (governor != null) return governor;
            }
            if (c.Group == GroupNone) break;
            if (GetOffer(c.Wanderer, lord, hiringParty, slots) is not Offer offer) continue;

            Hire(lord, clan, c, offer.Price, settlement, records);
            HirePartner(lord, clan, offer, c.Target, settlement, records);
            return c.Wanderer;
        }
        return governorTried ? null : TryHireGovernor(lord, clan, hiringParty, settlement, pool, villagePool, slots, records);
    }

    // What a wanderer and the partner who comes along ask, each for himself.
    private readonly struct Offer(int price, Hero? partner, int partnerPrice)
    {
        internal int Price { get; } = price;
        internal Hero? Partner { get; } = partner;
        internal int PartnerPrice { get; } = partnerPrice;
    }

    // Null: he or his partner refuses the lord, both together are too expensive, or the clan has no room for both.
    private static Offer? GetOffer(Hero wanderer, Hero lord, MobileParty hiringParty, int slots)
    {
        if (HiringPrice.Refuses(wanderer, lord)) return null;
        int price = HiringPrice.GetAiPrice(wanderer, lord, hiringParty);

        Hero? partner = Households.GetFreePartner(wanderer);
        if (partner == null) return HiringPrice.CanAfford(lord, price) ? new Offer(price, null, 0) : null;

        if (slots < Balance.Hiring.CoupleSlots || HiringPrice.Refuses(partner, lord)) return null;
        int partnerPrice = HiringPrice.GetAiPrice(partner, lord, hiringParty);
        return HiringPrice.CanAfford(lord, (long)price + partnerPrice) ? new Offer(price, partner, partnerPrice) : null;
    }

    // He rides in the same party when it has room for one more man, else he waits in the settlement for a party of the clan.
    private void HirePartner(Hero lord, Clan clan, Offer offer, MobileParty party, Settlement settlement, ServiceRecordsBehavior records)
    {
        Hero? partner = offer.Partner;
        if (partner == null) return;

        GiveGoldAction.ApplyBetweenCharacters(lord, partner, offer.PartnerPrice);
        bool rides = party.IsActive && party.LeaderHero?.Clan == clan && party.MapEvent == null && party.SiegeEvent == null
                     && party.Party.PartySizeLimit > party.MemberRoster.TotalManCount;
        if (rides)
        {
            _partyManagement.JoinParty(partner, clan, party);
        }
        else
        {
            AddCompanionAction.Apply(clan, partner);
            partner.UpdateHomeSettlement();
        }
        FinishHire(lord, clan, partner, settlement, records);
        if (WipLog.IsDebugEnabled) WipLog.Debug($"{partner.Name} comes along for {offer.PartnerPrice} gold{(rides ? string.Empty : " and waits in " + settlement?.Name)}.");
    }

    // For the clan's most valuable empty fief that no free lord or hired wanderer could govern: the wanderer who helps it most.
    // Nobody when Bellum Civile would refuse him the post: he would be paid for nothing, and the next lord would hire one more.
    private Hero? TryHireGovernor(Hero lord, Clan clan, MobileParty hiringParty, Settlement settlement, List<Hero> pool, List<Hero> villagePool,
        int slots, ServiceRecordsBehavior records)
    {
        if (!ModSettings.WandererGovernors || !GovernorRules.IsActiveFor(clan) || clan.Fiefs.Count == 0) return null;

        List<Town> fiefs = GovernorService.GetFiefsByValue(clan);
        for (int i = 0; i < fiefs.Count; i++)
        {
            Town fief = fiefs[i];
            if (!GovernorRules.IsOpen(fief) || GovernorRules.HasFreeCandidate(clan, fief)) continue;
            if (!BellumCompat.CanSupportGovernor(clan)) return null;

            Hero? best = null;
            float bestScore = 0f;
            Offer bestOffer = default;
            KeepBestGovernor(pool, fief, lord, hiringParty, slots, ref best, ref bestScore, ref bestOffer);
            KeepBestGovernor(villagePool, fief, lord, hiringParty, slots, ref best, ref bestScore, ref bestOffer);
            if (best == null) continue;

            GiveGoldAction.ApplyBetweenCharacters(lord, best, bestOffer.Price);
            AddCompanionAction.Apply(clan, best);
            best.UpdateHomeSettlement();
            FinishHire(lord, clan, best, settlement, records);
            ChangeGovernorAction.Apply(fief, best);
            HirePartner(lord, clan, bestOffer, hiringParty, settlement, records);
            if (WipLog.IsDebugEnabled) WipLog.Debug($"{lord.Name} hired {best.Name} for {bestOffer.Price} gold as governor of {fief.Name} (score {bestScore:0}).");
            return best;
        }
        return null;
    }

    private static void KeepBestGovernor(List<Hero> pool, Town fief, Hero lord, MobileParty hiringParty, int slots, ref Hero? best,
        ref float bestScore, ref Offer bestOffer)
    {
        for (int i = 0; i < pool.Count; i++)
        {
            Hero w = pool[i];
            float score = GovernorScore.Score(w, fief, out bool useful);
            if (!useful || score <= bestScore || !Campaign.Current.Models.ClanPoliticsModel.CanHeroBeGovernor(w)
                || EligibilityChecker.IsHeld(w) || GetOffer(w, lord, hiringParty, slots) is not Offer offer)
                continue;

            best = w;
            bestScore = score;
            bestOffer = offer;
        }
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
        FinishHire(lord, clan, wanderer, settlement, records);

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"{lord.Name} hired {wanderer.Name} for {price} gold ({(c.ByRole ? "role gap" : "fighter")}) into {c.Target.Name}.");
    }

    private void FinishHire(Hero lord, Clan clan, Hero wanderer, Settlement settlement, ServiceRecordsBehavior records)
    {
        records.StartContract(wanderer, lord);
        records.MarkHired(lord);

        if (ModSettings.TroopKit)
            _equipmentService.GiveTroopKit(wanderer, clan);

        if (ModSettings.ShowHireDepartureMessages)
            InformationManager.DisplayMessage(new InformationMessage(
                Texts.RecruitMessage(lord.Name, wanderer.Name, settlement != null ? settlement.Name : Texts.UnknownLocation).ToString()));
    }
}
