using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using WanderersInParties.Core;

namespace WanderersInParties.Models;

// WIP-FEATURE: Player companion hiring cost multiplier | gate: setting:PlayerCostMultiplier > 0 | Wrapper: wraps the active CompanionHiringPriceCalculationModel and scales its price, clamped to int range
internal class WipCompanionHiringPriceCalculationModel : CompanionHiringPriceCalculationModel
{
    public override int GetCompanionHiringPrice(Hero companion)
    {
        int result = BaseModel.GetCompanionHiringPrice(companion);
        float multiplier = ModSettings.PlayerCostMultiplier;
        if (result <= 0 || multiplier <= 0f)
            return result;

        long scaled = (long)(result * (double)multiplier);

        if (scaled > int.MaxValue) scaled = int.MaxValue;
        if (scaled < 0) scaled = 0;

        return (int)scaled;
    }
}
