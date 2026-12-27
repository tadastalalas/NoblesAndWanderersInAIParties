using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Models;

// WIP-FEATURE: A wanderer hired by an AI clan never starts an army; his party may join a lord's | gate: always (also with Wanderers Can Lead Parties off, for those who already lead) | Wrapper: wraps the active ArmyManagementCalculationModel; vanilla lets every party leader start an army, lord or not
internal class WipArmyManagementCalculationModel : ArmyManagementCalculationModel
{
    public override float AIMobilePartySizeRatioToCallToArmy => BaseModel.AIMobilePartySizeRatioToCallToArmy;

    public override float PlayerMobilePartySizeRatioToCallToArmy => BaseModel.PlayerMobilePartySizeRatioToCallToArmy;

    public override float MinimumNeededFoodInDaysToCallToArmy => BaseModel.MinimumNeededFoodInDaysToCallToArmy;

    public override float MaximumDistanceToCallToArmy => BaseModel.MaximumDistanceToCallToArmy;

    public override int InfluenceValuePerGold => BaseModel.InfluenceValuePerGold;

    public override int AverageCallToArmyCost => BaseModel.AverageCallToArmyCost;

    public override int CohesionThresholdForDispersion => BaseModel.CohesionThresholdForDispersion;

    public override float MaximumWaitTime => BaseModel.MaximumWaitTime;

    public override bool CanPlayerCreateArmy(out TextObject disabledReason) => BaseModel.CanPlayerCreateArmy(out disabledReason);

    public override int CalculatePartyInfluenceCost(MobileParty armyLeaderParty, MobileParty party) =>
        BaseModel.CalculatePartyInfluenceCost(armyLeaderParty, party);

    public override float DailyBeingAtArmyInfluenceAward(MobileParty armyMemberParty) =>
        BaseModel.DailyBeingAtArmyInfluenceAward(armyMemberParty);

    public override bool CanLordCreateArmy(MobileParty leaderParty, out MBList<MobileParty> possibleArmyMembers)
    {
        if (!ClanRules.IsHiredAiWanderer(leaderParty?.LeaderHero)) return BaseModel.CanLordCreateArmy(leaderParty, out possibleArmyMembers);
        possibleArmyMembers = [];
        return false;
    }

    public override int CalculateTotalInfluenceCost(Army army, float percentage) => BaseModel.CalculateTotalInfluenceCost(army, percentage);

    public override float GetPartySizeScore(MobileParty party) => BaseModel.GetPartySizeScore(party);

    public override bool CheckPartyEligibility(MobileParty party, out TextObject explanation) =>
        BaseModel.CheckPartyEligibility(party, out explanation);

    public override int GetPartyRelation(Hero hero) => BaseModel.GetPartyRelation(hero);

    public override ExplainedNumber CalculateDailyCohesionChange(Army army, bool includeDescriptions = false) =>
        BaseModel.CalculateDailyCohesionChange(army, includeDescriptions);

    public override int CalculateNewCohesion(Army army, PartyBase newParty, int calculatedCohesion, int sign) =>
        BaseModel.CalculateNewCohesion(army, newParty, calculatedCohesion, sign);

    public override int GetCohesionBoostInfluenceCost(Army army, int percentageToBoost = 100) =>
        BaseModel.GetCohesionBoostInfluenceCost(army, percentageToBoost);
}
