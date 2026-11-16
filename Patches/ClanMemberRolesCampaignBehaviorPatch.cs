using System.Collections.Generic;
using HarmonyLib;
using SandBox.CampaignBehaviors;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Clan screen "Follow me" toggle for clan members in the main party | gate: always (no hero toggled = vanilla pick) | Postfix: replace vanilla's single auto-follower with the toggled heroes
[HarmonyPatch(typeof(ClanMemberRolesCampaignBehavior), "UpdateAccompanyingCharacters")]
internal static class ClanMemberRolesCampaignBehaviorUpdateAccompanyingCharactersPatch
{
    // ____isFollowingPlayer = private field "_isFollowingPlayer" (Patching-Injections.md → ___fields).
    private static void Postfix(List<Hero> ____isFollowingPlayer)
    {
        FollowPlayerBehavior? behavior = FollowPlayerBehavior.Instance;
        if (behavior == null || ____isFollowingPlayer == null || !behavior.HasEligibleFollower()) return;
        ____isFollowingPlayer.Clear();
        behavior.AddEligibleFollowers(____isFollowingPlayer);
    }
}

// WIP-FEATURE: Clan lords and companions following you also enter the lord's hall (not the arena) | gate: setting:FollowersEnterLordsHall | Postfix: widen vanilla's center/tavern-only entrance list
[HarmonyPatch(typeof(ClanMemberRolesCampaignBehavior), "AddClanMembersAsAccompanyingCharacter")]
internal static class ClanMemberRolesCampaignBehaviorAddClanMembersAsAccompanyingCharacterPatch
{
    private static void Postfix(Hero member)
    {
        if (!ModSettings.FollowersEnterLordsHall || member == null) return;
        LocationComplex? complex = LocationComplex.Current;
        AccompanyingCharacter? follower = PlayerEncounter.LocationEncounter?.GetAccompanyingCharacter(member.CharacterObject);
        if (complex == null || follower == null) return;
        Location? center = complex.GetLocationWithId(VanillaIds.CenterLocation);
        Location? villageCenter = complex.GetLocationWithId(VanillaIds.VillageCenterLocation);
        Location? tavern = complex.GetLocationWithId(VanillaIds.TavernLocation);
        Location? hall = complex.GetLocationWithId(VanillaIds.LordsHallLocation);
        if (hall == null) return;
        // Full list re-applied: safe whether vanilla's AllowEntranceToLocations adds or replaces.
        follower.AllowEntranceToLocations(x => x == center || x == villageCenter || x == tavern || x == hall);
    }
}
