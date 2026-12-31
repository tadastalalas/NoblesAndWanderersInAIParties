using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// Hiring price and relation rules, the same for AI lords and the player.
internal static class HiringPrice
{
    // Vanilla DefaultCompanionHiringPriceCalculationModel.GetCompanionHiringPrice, computed for the hiring lord instead of the player:
    // his own Steward.PaidInPromise / Trade.GreatInvestor perks; the town is the wanderer's town, else the town nearest the hirer's party.
    internal static int GetVanillaPrice(Hero wanderer, Hero hirer, MobileParty? hirerParty)
    {
        ExplainedNumber stat = new(0f);
        Town? town = wanderer.CurrentSettlement?.Town;
        MobileParty? nearParty = hirerParty ?? hirer.PartyBelongedTo ?? wanderer.PartyBelongedTo;
        if (town == null && nearParty != null)
            town = SettlementHelper.FindNearestTownToMobileParty(nearParty, MobileParty.NavigationType.All);

        float gear = 0f;
        AddGearPrice(wanderer.CharacterObject.Equipment, town, ref gear);
        AddGearPrice(wanderer.CharacterObject.FirstCivilianEquipment, town, ref gear);
        stat.Add(gear * Balance.Hiring.GearValueShare);
        stat.Add(wanderer.CharacterObject.Level * Balance.Hiring.PricePerLevel);

        if (hirer.IsPartyLeader && hirer.GetPerkValue(DefaultPerks.Steward.PaidInPromise))
            stat.AddFactor(DefaultPerks.Steward.PaidInPromise.PrimaryBonus);
        if (hirer.PartyBelongedTo != null)
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Trade.GreatInvestor, hirer.PartyBelongedTo, false, ref stat);
        return (int)stat.ResultNumber;
    }

    // AI price: vanilla price for the hirer × relation factor × Hiring Price Multiplier.
    internal static int GetAiPrice(Hero wanderer, Hero hirer, MobileParty? hirerParty) =>
        ApplyModifiers(GetVanillaPrice(wanderer, hirer, hirerParty), wanderer.GetRelation(hirer));

    internal static int ApplyModifiers(int price, int relation)
    {
        if (price <= 0) return price;
        double scaled = price * (double)RelationFactor(relation) * ModSettings.HiringPriceMultiplier;
        if (scaled > int.MaxValue) return int.MaxValue;
        return scaled < 0d ? 0 : (int)scaled;
    }

    // The wanderer refuses a hirer he dislikes this much, and for a year one whose clan he left in anger (AI lords and the player).
    internal static bool Refuses(Hero wanderer, Hero hirer) =>
        wanderer.GetRelation(hirer) <= Balance.Hiring.RefuseRelation
        || ServiceRecordsBehavior.Instance?.LeftInAnger(wanderer, hirer.Clan) == true;

    // AI lords spend at most this share of their own gold on one hire (also on renewal).
    // long: the prices of a couple together.
    internal static bool CanAfford(Hero payer, long price) => price <= payer.Gold * ModSettings.MaxHireGoldShare;

    private static float RelationFactor(int relation)
    {
        if (relation <= Balance.Hiring.DislikeRelation) return Balance.Hiring.DislikePriceFactor;
        if (relation >= Balance.Hiring.FriendRelation) return Balance.Hiring.FriendPriceFactor;
        if (relation >= Balance.Hiring.LikeRelation) return Balance.Hiring.LikePriceFactor;
        return 1f;
    }

    private static void AddGearPrice(Equipment equipment, Town? town, ref float total)
    {
        if (equipment == null) return;
        for (EquipmentIndex i = EquipmentIndex.WeaponItemBeginSlot; i < EquipmentIndex.NumEquipmentSetSlots; i++)
        {
            EquipmentElement element = equipment[i];
            if (element.Item == null) continue;
            total += town != null ? town.GetItemPrice(element) : element.ItemValue;
        }
    }
}
