using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Party integrity diagnostics: parties in a state that crashes vanilla's AI or wage calculation, or led by a wanderer hired by an AI clan, are written to the mod log with their leader and roster, and so is who left a party leader without a clan, put such a wanderer in command or created a party for one (stack trace) | gate: always (log file only, never repairs)
public sealed class WipPartyIntegrityBehavior : CampaignBehaviorBase
{
    public WipPartyIntegrityBehavior() => PartyIntegrity.StartSession();

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, OnHourlyTick);
        CampaignEvents.OnHeroChangedClanEvent.AddNonSerializedListener(this, OnHeroChangedClan);
        CampaignEvents.OnPartyLeaderChangedEvent.AddNonSerializedListener(this, OnPartyLeaderChanged);
        CampaignEvents.MobilePartyCreated.AddNonSerializedListener(this, OnMobilePartyCreated);
    }

    public override void SyncData(IDataStore dataStore) { }

    private static void OnSessionLaunched(CampaignGameStarter starter)
    {
        PartyIntegrity.LogLeaderPatchOwners();
        PartyIntegrity.ScanAll("after the campaign was started or loaded");
    }

    private static void OnHourlyTick() => PartyIntegrity.ScanAll("hourly check");

    private static void OnHeroChangedClan(Hero hero, Clan oldClan) =>
        PartyIntegrity.CheckClanlessLeader(hero, $"Hero.Clan was changed (old clan {oldClan?.StringId ?? "none"})");

    private static void OnPartyLeaderChanged(MobileParty party, Hero oldLeader) => PartyIntegrity.CheckNewLeader(party, oldLeader);

    private static void OnMobilePartyCreated(MobileParty party) => PartyIntegrity.CheckNewParty(party);
}
