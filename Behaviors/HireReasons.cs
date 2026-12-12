using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// Reasons an AI lord has to hire a wanderer or take a noble along: a party role gap, or a fighter.
internal static class HireReasons
{
    internal static int BestCombatSkill(Hero hero) => hero.GetSkillValue(TroopKitBuilder.GetTopWeaponSkill(hero));

    internal static bool IsFighter(Hero hero) => BestCombatSkill(hero) >= ModSettings.FighterMinCombatSkill;

    // Rank of the first role (Surgeon, Quartermaster, Scout, Engineer) he beats everyone else in the party for, by at least 1;
    // RoleHireRanker.NoRole when none, or when he could not hold a role (AI party roles off, or a noble while nobles can't hold roles).
    internal static int RoleRank(Hero hero, MobileParty party, out int gain)
    {
        gain = 0;
        if (!ModSettings.EnableAiPartyRoles || (hero.IsLord && !ModSettings.AiRolesAllowNobles))
            return RoleHireRanker.NoRole;
        return RoleHireRanker.Rank(hero, party, ModSettings.AiRolesMinSkill, ModSettings.AiRolesAllowNobles, out gain);
    }

    internal static bool FillsRoleGap(Hero hero, MobileParty party) => RoleRank(hero, party, out _) < RoleHireRanker.NoRole;

    internal static bool HoldsPartyRole(Hero hero)
    {
        MobileParty? party = hero.PartyBelongedTo;
        if (party == null || party.LeaderHero == hero) return false;
        PartyRole[] roles = AiPartyRoleBehavior.Roles;
        for (int i = 0; i < roles.Length; i++)
        {
            if (party.GetRoleHolder(roles[i]) == hero) return true;
        }
        return false;
    }

    // A hero riding in a party still has a reason to be there: he is a fighter, holds a role, or still beats everyone else for one.
    internal static bool HasReasonToStay(Hero hero)
    {
        MobileParty? party = hero.PartyBelongedTo;
        return party != null && (IsFighter(hero) || HoldsPartyRole(hero) || FillsRoleGap(hero, party));
    }
}
