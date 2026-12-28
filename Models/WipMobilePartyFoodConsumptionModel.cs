using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Models;

// WIP-FEATURE: A party led by a wanderer hired by an AI clan eats and buys food like a lord's | gate: always | Wrapper: wraps the active MobilePartyFoodConsumptionModel; vanilla lets only parties of lords, the player's clan and minor factions eat (its food buying asks the same model)
internal class WipMobilePartyFoodConsumptionModel : MobilePartyFoodConsumptionModel
{
    public override int NumberOfMenOnMapToEatOneFood => BaseModel.NumberOfMenOnMapToEatOneFood;

    public override ExplainedNumber CalculateDailyBaseFoodConsumptionf(MobileParty party, bool includeDescription = false) =>
        BaseModel.CalculateDailyBaseFoodConsumptionf(party, includeDescription);

    public override ExplainedNumber CalculateDailyFoodConsumptionf(MobileParty party, ExplainedNumber baseConsumption) =>
        BaseModel.CalculateDailyFoodConsumptionf(party, baseConsumption);

    public override bool DoesPartyConsumeFood(MobileParty mobileParty) =>
        BaseModel.DoesPartyConsumeFood(mobileParty) || IsLedByHiredWanderer(mobileParty);

    internal static bool IsLedByHiredWanderer(MobileParty mobileParty) =>
        mobileParty.IsActive && mobileParty.IsLordParty && ClanRules.IsHiredAiWanderer(mobileParty.LeaderHero);
}
