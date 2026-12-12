using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using WanderersInParties.Behaviors;

namespace WanderersInParties.Models;

// WIP-FEATURE: Player hiring price: relation modifiers and Hiring Price Multiplier, the same rules AI lords use | gate: always (100% and a neutral relation = the base price) | Wrapper: wraps the active CompanionHiringPriceCalculationModel and scales its price
internal class WipCompanionHiringPriceCalculationModel : CompanionHiringPriceCalculationModel
{
    public override int GetCompanionHiringPrice(Hero companion)
    {
        int result = BaseModel.GetCompanionHiringPrice(companion);
        Hero? player = Hero.MainHero;
        if (companion == null || player == null || companion == player) return result;
        return HiringPrice.ApplyModifiers(result, companion.GetRelation(player));
    }
}
