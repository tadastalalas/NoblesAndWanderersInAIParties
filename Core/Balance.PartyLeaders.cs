namespace WanderersInParties.Core;

internal static partial class Balance
{
    // Copies of vanilla DisbandPartyCampaignBehavior private consts (same in 1.4.8 and 1.5.7), used where the mod repeats its
    // choice of a new leader for an AI party. Keep them equal to vanilla.
    internal static class PartyLeaders
    {
        // DisbandPartySizeLimitForAIParties: an AI party with fewer roster lines just disbands, nobody is sent to lead it.
        internal const int DisbandPartySizeLimitForAiParties = 10;

        // DisbandDelayTimeAsDays: how long a party with no hero to lead it waits before it disbands.
        internal const float DisbandDelayDays = 1f;
    }
}
