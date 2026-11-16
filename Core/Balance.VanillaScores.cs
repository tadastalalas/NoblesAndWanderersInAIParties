namespace WanderersInParties.Core;

internal static partial class Balance
{
    // Copies of vanilla HeroSpawnCampaignBehavior numbers (GetHeroPartyCommandScore / CalculateScoreToCreateParty).
    // Keep them equal to vanilla, or the mod's "will vanilla give him a party" guess goes wrong.
    internal static class VanillaScores
    {
        // Vanilla spawns a lord party only when hero score + clan score is above this.
        internal const float SpawnThreshold = 100f;

        // Hero command score: skill weights.
        internal const float TacticsWeight = 3f;
        internal const float LeadershipWeight = 2f;

        // Hero command score: bonus for the clan leader, bonus for not being a governor, penalty for non-combatants.
        internal const float ClanLeaderBonus = 1000f;
        internal const float NotGovernorBonus = 500f;
        internal const float NoncombatantPenalty = -5000f;

        // Clan party score: per fief, minus per existing war party, per gold, minor faction bonus, no-war-party bonus.
        internal const float PerFief = 100f;
        internal const float PerWarParty = 100f;
        internal const float PerGold = 0.01f;
        internal const float MinorFactionBonus = 200f;
        internal const float NoWarPartyBonus = 200f;
    }
}
