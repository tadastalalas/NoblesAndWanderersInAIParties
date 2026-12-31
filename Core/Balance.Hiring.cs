using TaleWorlds.CampaignSystem;

namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Hiring
    {
        // Vanilla DefaultCompanionHiringPriceCalculationModel: half the town price of battle + first civilian gear, plus level × this.
        internal const float GearValueShare = 0.5f;
        internal const int PricePerLevel = 10;

        // Relation of the wanderer with the hirer: refuses at or below RefuseRelation; price factor by band.
        internal const int RefuseRelation = -20;
        internal const int DislikeRelation = -10;
        internal const int LikeRelation = 10;
        internal const int FriendRelation = 20;
        internal const float DislikePriceFactor = 1.2f;
        internal const float LikePriceFactor = 0.8f;
        internal const float FriendPriceFactor = 0.5f;

        // A wanderer leaves in anger when his relation with the leader of his clan falls below this (vanilla deletes a companion of
        // the player at the same value), and doesn't work for that clan again for this many days.
        internal const int LeaveRelation = -10;
        // AI clans while Bellum Civile's loyalty system is on: from there on companions of the player may leave (its CompanionLoyaltyBehavior).
        internal const int LeaveRelationWithBellum = -40;
        internal static int AngerDays => CampaignTime.DaysInYear;

        // Companion slots a married couple needs.
        internal const int CoupleSlots = 2;

        // The clan leader's party may hold this many times the normal party share of wanderers.
        internal const int LeaderPartyShareFactor = 2;
    }
}
