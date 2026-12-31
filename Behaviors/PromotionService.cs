using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Yearly merit promotion: on the first day of summer each AI clan leader may raise his best-serving wanderer to the nobility (years of service, battles won, enemies defeated; a party role or leading a party halves the battle requirements), below the clan's family size cap; a hired spouse is raised, too | gate: managed AI clans, one promotion per clan per year
internal class PromotionService
{
    private readonly EquipmentService _equipmentService;

    internal PromotionService(EquipmentService equipmentService)
    {
        _equipmentService = equipmentService;
    }

    internal void ReviewPromotion(Clan clan)
    {
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        BattleRecordsBehavior? battles = BattleRecordsBehavior.Instance;
        Hero leader = clan.Leader;
        if (records == null || battles == null || leader == null || !leader.IsAlive || leader.IsChild) return;
        if (records.PromotedThisYear(clan) || CountNobles(clan) >= GetNobleCap(clan)) return;

        Hero? best = null;
        List<Hero> wanderers = ClanRules.GetWanderers(clan);
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            if (!IsCandidate(w, clan, records, battles)) continue;
            if (best == null || CompareMerit(w, best, records, battles) > 0) best = w;
        }

        if (best == null) return;

        TextObject fullName = best.Name;
        Promote(best, clan, leader, countsForClanYear: true);

        if (ModSettings.ShowPromotionMessages)
            InformationManager.DisplayMessage(new InformationMessage(Texts.PromotionMessage(leader.Name, fullName, clan.Name).ToString()));
    }

    // Without the children of hired wanderers, whom Bellum Civile makes lords, too.
    private static int CountNobles(Clan clan)
    {
        int count = 0;
        for (int i = 0; i < clan.AliveLords.Count; i++)
        {
            if (!Households.IsChildOfHired(clan.AliveLords[i])) count++;
        }
        return count;
    }

    // Living lords of the clan, children included, must stay below this (vanilla's birth soft cap unless overridden).
    private static int GetNobleCap(Clan clan)
    {
        int cap = ModSettings.NobleCapOverride;
        return cap > 0 ? cap : Balance.Promotion.NobleCapBase + Balance.Promotion.NobleCapPerTier * clan.Tier;
    }

    private static bool IsCandidate(Hero w, Clan clan, ServiceRecordsBehavior records, BattleRecordsBehavior battles)
    {
        if (w.HeroState != Hero.CharacterStates.Active || w.IsChild || !EligibilityChecker.CanTransferHero(w) || EligibilityChecker.IsHeld(w)) return false;
        if (ModSettings.PromoteSameCulture && w.Culture != clan.Culture) return false;

        records.EnsureContract(w);
        if (records.GetServiceYears(w) < ModSettings.PromotionYearsOfService) return false;

        int wonNeeded = ModSettings.PromotionBattlesWon;
        int defeatedNeeded = ModSettings.PromotionEnemiesDefeated;
        if (ModSettings.PromotionRoleHalvesRequirements && (w.IsPartyLeader || HireReasons.HoldsPartyRole(w)))
        {
            int divisor = Balance.Promotion.RoleRequirementDivisor;
            wonNeeded = (wonNeeded + divisor - 1) / divisor;
            defeatedNeeded = (defeatedNeeded + divisor - 1) / divisor;
        }

        return battles.GetBattlesWon(w) >= wonNeeded && battles.GetDefeatedTotal(w.CharacterObject) >= defeatedNeeded;
    }

    // Most battles won, then most enemies defeated, then longest service.
    private static int CompareMerit(Hero a, Hero b, ServiceRecordsBehavior records, BattleRecordsBehavior battles)
    {
        int result = battles.GetBattlesWon(a).CompareTo(battles.GetBattlesWon(b));
        if (result != 0) return result;
        result = battles.GetDefeatedTotal(a.CharacterObject).CompareTo(battles.GetDefeatedTotal(b.CharacterObject));
        if (result != 0) return result;
        return records.GetServiceDays(a).CompareTo(records.GetServiceDays(b));
    }

    // Lowest merit first: the wanderer a clan over its companion limit lets go.
    internal static Hero? FindLowestMerit(List<Hero> wanderers)
    {
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        BattleRecordsBehavior? battles = BattleRecordsBehavior.Instance;
        if (records == null || battles == null) return null;

        Hero? worst = null;
        for (int i = 0; i < wanderers.Count; i++)
        {
            Hero w = wanderers[i];
            if (!EligibilityChecker.CanTransferHero(w)) continue;
            if (worst == null || CompareMerit(w, worst, records, battles) < 0) worst = w;
        }
        return worst;
    }

    // AI and player promotions write the same record (encyclopedia line). The contract ends. A hired spouse becomes a noble with him;
    // one who is held or in a battle right now stays a wanderer of the clan.
    internal void Promote(Hero wanderer, Clan clan, Hero leader, bool countsForClanYear)
    {
        Hero? partner = Households.GetHiredPartner(wanderer);
        PromoteOne(wanderer, clan, leader, countsForClanYear, countsForClanYear ? PromotionReasons.Merit : PromotionReasons.Chosen);
        if (partner == null || !partner.IsActive || partner.IsChild || !EligibilityChecker.CanTransferHero(partner) || EligibilityChecker.IsHeld(partner)) return;

        TextObject partnerName = partner.Name;
        PromoteOne(partner, clan, leader, false, PromotionReasons.Partner);
        if (clan == Clan.PlayerClan || ModSettings.ShowPromotionMessages)
            InformationManager.DisplayMessage(new InformationMessage(Texts.PromotionMessage(leader.Name, partnerName, clan.Name).ToString()));
    }

    private void PromoteOne(Hero wanderer, Clan clan, Hero leader, bool countsForClanYear, string reason)
    {
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        BattleRecordsBehavior? battles = BattleRecordsBehavior.Instance;
        if (records != null && battles != null)
        {
            Settlement? place = battles.TryGetLargestVictory(wanderer, out _, out _, out Settlement? p) ? p : null;
            records.RecordPromotion(wanderer, clan, leader, records.GetServiceYears(wanderer),
                battles.GetBattlesWon(wanderer), battles.GetDefeatedTotal(wanderer.CharacterObject), place, countsForClanYear);
            records.EndService(wanderer);
        }

        PromoteWandererToNoble(wanderer, clan);
        WanderersInPartiesBehavior.Instance?.Contracts.EndRelease(wanderer, ReleaseEndReasons.BecameLord);
        ServiceNotices.Raise(NoticeKinds.Promoted, wanderer, clan, reason);
    }

    private void PromoteWandererToNoble(Hero wanderer, Clan clan)
    {
        // Without a clan only between these two lines: no warning when he leads a party.
        PartyIntegrity.IsPromoting = true;
        try
        {
            wanderer.CompanionOf = null;
            wanderer.Clan = clan;
        }
        finally
        {
            PartyIntegrity.IsPromoting = false;
        }

        if (ModSettings.ChangeName)
            wanderer.SetName(wanderer.FirstName, wanderer.FirstName);

        wanderer.SetNewOccupation(Occupation.Lord);
        if (clan != Clan.PlayerClan)
            _equipmentService.GiveNobleKit(wanderer);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"{wanderer.Name} promoted to noble in {clan.Name}.");
    }
}
