using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using WanderersInParties.Compat;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// When does a wanderer leave a clan because he dislikes its leader? One answer for the patch that stops vanilla and for our own rule.
internal static class BadRelationRule
{
    private static readonly MethodBase? Vanilla = AccessTools.Method(typeof(CompanionRolesCampaignBehavior), "OnHeroRelationChanged");

    // Below this relation he leaves in anger. Null: another mod decides.
    // Bellum Civile always patches the vanilla method, also while its loyalty system is off, so it is asked and its patch doesn't count.
    // Its loyalty system only knows the player's clan; wanderers of AI clans then leave at the limit it has for his companions.
    internal static int? GetLimit(Clan clan)
    {
        bool? loyalty = BellumCompat.IsLoyaltyEnabled();
        if (OtherPatches.Replace(Vanilla, loyalty.HasValue ? BellumCompat.HarmonyId : null)) return null;
        if (loyalty != true) return Balance.Hiring.LeaveRelation;
        return clan == Clan.PlayerClan ? null : Balance.Hiring.LeaveRelationWithBellum;
    }
}
