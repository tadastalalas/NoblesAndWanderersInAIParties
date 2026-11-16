using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

internal class RecruitmentService
{
    private readonly PartyManagementService _partyManagement;
    private readonly EquipmentService _equipmentService;

    internal RecruitmentService(PartyManagementService partyManagement, EquipmentService equipmentService)
    {
        _partyManagement = partyManagement;
        _equipmentService = equipmentService;
    }

    internal void TryRecruitWanderersForClan(Clan clan, IEnumerable<Hero> availableWanderers, Settlement settlement, MobileParty hiringParty)
    {
        if (ModSettings.RecruitmentProbability <= 0 || ModSettings.MaxWanderersClan <= 0)
            return;

        if (clan?.Leader == null)
            return;

        int max = ModSettings.MaxWanderersClan + clan.Tier * ModSettings.MaxWanderersClanTier;
        int count = 0;
        foreach (Hero h in clan.Companions)
            if (h.IsWanderer && h.IsAlive) count++;

        bool preferRoles = ModSettings.EnableAiPartyRoles && ModSettings.PreferRoleWanderers && hiringParty != null;
        List<Hero> pool = [.. availableWanderers];
        while (pool.Count > 0 && count < max)
        {
            int rank = RoleHireRanker.NoRole;
            int index = preferRoles
                ? RoleHireRanker.PickNext(pool, hiringParty, ModSettings.AiRolesMinSkill, ModSettings.AiRolesAllowNobles, out rank)
                : 0;
            Hero wanderer = pool[index];
            pool.RemoveAt(index);
            if (ModSettings.SameCulture && wanderer.Culture != clan.Culture) continue;

            float chance = ModSettings.RecruitmentProbability
                           * (rank < RoleHireRanker.NoRole ? ModSettings.RoleHireChanceMultiplier : 1f);
            if (MBRandom.RandomFloat >= chance) continue;

            int cost = CalculateCost(wanderer);
            if (clan.Leader.Gold < cost) continue;
            if (!_partyManagement.AssignWandererToParty(wanderer, clan, hiringParty)) continue;

            clan.Leader.Gold -= cost;

            if (ModSettings.TroopKit)
                _equipmentService.GiveTroopKit(wanderer, clan);

            count++;

            if (ModSettings.ShowRecruitmentMessages)
                ShowRecruitmentMessage(clan.Leader, wanderer, settlement);
        }
    }

    private static int CalculateCost(Hero wanderer)
    {
        int value = 0;
        Equipment eq = wanderer.BattleEquipment;
        for (int i = 0; i < Equipment.EquipmentSlotLength; i++)
            if (!eq[i].IsEmpty) value += eq[i].ItemValue;
        return (int)(wanderer.Level * value * ModSettings.CostMultiplier);
    }

    private static void ShowRecruitmentMessage(Hero lord, Hero wanderer, Settlement settlement) =>
        InformationManager.DisplayMessage(new InformationMessage(
            Texts.RecruitMessage(lord.Name, wanderer.Name, settlement != null ? settlement.Name : Texts.UnknownLocation).ToString()));
}
