using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using WanderersInParties.Core;

namespace WanderersInParties.Models;

// WIP-FEATURE: Companion limit (base + per clan tier) for the player and every AI clan; AI lords hire up to it | gate: setting:EnableCompanions | Wrapper: wraps the active ClanTierModel; everything above vanilla's base (perks, other mods' bonuses) stays on top of the new base
internal class WipClanTierModel : ClanTierModel
{
    public override int MinClanTier => BaseModel.MinClanTier;

    public override int MaxClanTier => BaseModel.MaxClanTier;

    public override int MercenaryEligibleTier => BaseModel.MercenaryEligibleTier;

    public override int VassalEligibleTier => BaseModel.VassalEligibleTier;

    public override int BannerEligibleTier => BaseModel.BannerEligibleTier;

    public override int RebelClanStartingTier => BaseModel.RebelClanStartingTier;

    public override int CompanionToLordClanStartingTier => BaseModel.CompanionToLordClanStartingTier;

    public override int CalculateInitialRenown(Clan clan) => BaseModel.CalculateInitialRenown(clan);

    public override int CalculateInitialInfluence(Clan clan) => BaseModel.CalculateInitialInfluence(clan);

    public override int CalculateTier(Clan clan) => BaseModel.CalculateTier(clan);

    public override (ExplainedNumber, bool) HasUpcomingTier(Clan clan, out TextObject extraExplanation, bool includeDescriptions = false) =>
        BaseModel.HasUpcomingTier(clan, out extraExplanation, includeDescriptions);

    public override int GetRequiredRenownForTier(int tier) => BaseModel.GetRequiredRenownForTier(tier);

    public override int GetPartyLimitForTier(Clan clan, int clanTierToCheck) => BaseModel.GetPartyLimitForTier(clan, clanTierToCheck);

    // Perk bonus = base model's result − vanilla base, so perks and bonuses of mods below in the chain stay on top of the new base.
    public override int GetCompanionLimit(Clan clan)
    {
        int result = BaseModel.GetCompanionLimit(clan);
        if (!ModSettings.EnableCompanions) return result;

        int vanillaBase = clan.Tier + Balance.CompanionLimit.VanillaBaseLimit;

        int perkBonus = result - vanillaBase;

        int newBase = vanillaBase;
        int maxCompanions = ModSettings.MaxCompanions;
        if (maxCompanions >= 0)
            newBase = maxCompanions;
        int maxCompanionsTier = ModSettings.MaxCompanionsTier;
        if (maxCompanionsTier >= 0)
            newBase += clan.Tier * maxCompanionsTier;

        return newBase == 0 ? newBase : newBase + perkBonus;
    }
}
