namespace WanderersInParties.Core;

internal static partial class Balance
{
    internal static class Companions
    {
        // Daily chance vanilla removes a free wanderer (CompanionsCampaignBehavior.KillChance).
        internal const float VanillaKillChance = 0.1f;

        // Days after death before vanilla's WeeklyTick unregisters a dead wanderer.
        internal const float DeadWandererRecordDays = 40f;

        // Spawned tavern wanderer age = coming of age + this offset + random(0..SpawnAgeRandomRange-1), as vanilla.
        internal const int SpawnAgeOffset = 5;
        internal const int SpawnAgeRandomRange = 12;
    }
}
