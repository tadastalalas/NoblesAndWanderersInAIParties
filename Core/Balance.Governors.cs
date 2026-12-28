namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Governors
    {
        // Score of one governor perk that works in the fief.
        internal const float PerkScore = 10f;

        // Score of one perk that works only in a siege; alone it doesn't make a governor useful.
        internal const float SiegePerkCastleScore = 5f;
        internal const float SiegePerkTownScore = 4f;

        // Score per skill point.
        internal const float StewardWeight = 0.2f;
        internal const float EngineeringWeight = 0.2f;
        internal const float MedicineWeight = 0.1f;

        // Without a working perk, this much of one of the two skills makes a governor useful.
        internal const int MinSteward = 100;
        internal const int MinEngineering = 100;

        // Bonus for a governor of the fief's own culture; alone it doesn't make a governor useful.
        internal const float SameCultureBonus = 20f;

        // Bonus for a lord the clan doesn't need as a commander: a noncombatant, a weak one, or no party slot is free.
        internal const float NotNeededBonus = 20f;

        // Command score by skills alone (VanillaScores.CommandSkillScore) below this = weak commander.
        internal const float WeakCommandScore = 600f;

        // Vanilla ClanVariablesCampaignBehavior.UpdateGovernorsOfClan: a rival's score counts this much against the current governor.
        internal const float RivalFactor = 0.75f;

        // Which fief gets the best governor first, as vanilla rates them (its distance term is left out).
        internal const float TownValue = 3f;
        internal const float CastleValue = 1f;
        internal const float ProsperityDivisor = 1000f;
        internal const float ForeignCultureFactor = 0.5f;
    }
}
