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

        // The clan leader's party may hold this many times the normal party share of wanderers.
        internal const int LeaderPartyShareFactor = 2;
    }
}
