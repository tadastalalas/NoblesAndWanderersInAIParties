using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SandBox.CampaignBehaviors;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.MountAndBlade;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Clan screen "Follow me" toggle for clan members in the main party | gate: always (no hero toggled = vanilla single follower)
public sealed class FollowPlayerBehavior : CampaignBehaviorBase
{
    private const string FollowersKey = "wip_followplayer_heroes";

    // Private vanilla method — re-verify name against dnSpy after game updates.
    private static readonly MethodInfo? UpdateAccompanyingCharacters =
        AccessTools.Method(typeof(ClanMemberRolesCampaignBehavior), "UpdateAccompanyingCharacters");

    private List<Hero> _followers = [];

    internal static FollowPlayerBehavior? Instance { get; private set; }

    public FollowPlayerBehavior() => Instance = this;

    public override void RegisterEvents()
    {
        CampaignEvents.HeroKilledEvent.AddNonSerializedListener(this, OnHeroKilled);
        CampaignEvents.CompanionRemoved.AddNonSerializedListener(this, OnCompanionRemoved);
    }

    // Keys: wip_followplayer_heroes
    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData(FollowersKey, ref _followers);
        _followers ??= [];
    }

    internal bool IsFollowing(Hero hero) => hero != null && _followers.Contains(hero);

    internal static bool CanFollow(Hero hero) =>
        hero != null && hero != Hero.MainHero && hero.IsAlive && !hero.IsPrisoner
        && hero.Clan == Clan.PlayerClan && hero.PartyBelongedTo == MobileParty.MainParty
        && hero.Age >= Campaign.Current.Models.AgeModel.HeroComesOfAge;

    internal void SetFollowing(Hero hero, bool follow)
    {
        if (hero == null) return;
        if (!follow) _followers.Remove(hero);
        else if (!_followers.Contains(hero)) _followers.Add(hero);
        RefreshVanillaFollowers();
    }

    internal bool HasEligibleFollower()
    {
        for (int i = 0; i < _followers.Count; i++)
            if (IsEligibleNow(_followers[i])) return true;
        return false;
    }

    internal void AddEligibleFollowers(List<Hero> target)
    {
        for (int i = 0; i < _followers.Count; i++)
        {
            Hero hero = _followers[i];
            if (IsEligibleNow(hero) && !target.Contains(hero)) target.Add(hero);
        }
    }

    private static bool IsEligibleNow(Hero hero) => CanFollow(hero) && !hero.IsWounded;

    // From the settlement menu, rebuild vanilla's list now; inside a scene the change applies on the next scene load.
    private static void RefreshVanillaFollowers()
    {
        if (Mission.Current != null || PlayerEncounter.LocationEncounter == null || LocationComplex.Current == null) return;
        Settlement? settlement = MobileParty.MainParty?.CurrentSettlement;
        if (settlement == null || !(settlement.IsTown || settlement.IsCastle || settlement.IsVillage)) return;
        ClanMemberRolesCampaignBehavior? vanilla = Campaign.Current?.GetCampaignBehavior<ClanMemberRolesCampaignBehavior>();
        if (vanilla != null) UpdateAccompanyingCharacters?.Invoke(vanilla, null);
    }

    private void OnHeroKilled(Hero victim, Hero killer, KillCharacterAction.KillCharacterActionDetail detail, bool showNotification) =>
        _followers.Remove(victim);

    // Vanilla keeps him in its own list until the player leaves the settlement, so one who left the clan while the player waits in
    // a town would still walk with him in the next scene (ClanMemberRolesCampaignBehavior.BeforeMissionOpened, 1.5.7).
    private void OnCompanionRemoved(Hero companion, RemoveCompanionAction.RemoveCompanionDetail detail)
    {
        _followers.Remove(companion);
        Campaign.Current?.GetCampaignBehavior<ClanMemberRolesCampaignBehavior>()?.RemoveFollowingHero(companion);
    }
}
