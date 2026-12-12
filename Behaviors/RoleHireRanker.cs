using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Party role gap as a reason to hire a wanderer or take a noble along | gate: setting:EnableAiPartyRoles (+ AiRolesAllowNobles for nobles); hiring order by setting:PreferRoleWanderers
// Role order: Surgeon -> Quartermaster -> Scout -> Engineer. A hero fills a gap when he beats everyone else in the party for the role by at least 1.
internal static class RoleHireRanker
{
    private static readonly PartyRole[] Priority = [PartyRole.Surgeon, PartyRole.Quartermaster, PartyRole.Scout, PartyRole.Engineer];

    internal static int NoRole => Priority.Length;

    // Priority of the first role he fills (lower = more wanted), NoRole if none. gain = his skill minus the best of everyone else.
    internal static int Rank(Hero hero, MobileParty party, int minSkill, bool allowNobles, out int gain)
    {
        gain = 0;
        if (party?.MemberRoster == null || party.LeaderHero == null || party.LeaderHero == hero) return NoRole;

        ClanMemberPartyRoleModel model = Campaign.Current.Models.ClanMemberPartyRoleModel;
        for (int p = 0; p < Priority.Length; p++)
        {
            SkillObject skill = model.GetRelevantSkillForPartyRole(Priority[p]);
            if (skill == null) continue;
            int value = hero.GetSkillValue(skill);
            int roleGain = value - BestInParty(party, skill, allowNobles, hero);
            if (value >= minSkill && roleGain > 0)
            {
                gain = roleGain;
                return p;
            }
        }
        return NoRole;
    }

    // Best skill among the leader and the party's heroes who could hold the role, the candidate himself excluded.
    private static int BestInParty(MobileParty party, SkillObject skill, bool allowNobles, Hero candidate)
    {
        Hero leader = party.LeaderHero;
        TroopRoster roster = party.MemberRoster;
        int best = leader.GetSkillValue(skill);
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject ch = roster.GetCharacterAtIndex(i);
            Hero? h = ch?.IsHero == true ? ch.HeroObject : null;
            if (h == null || h == leader || h == candidate || h.IsChild) continue;
            if (!allowNobles && h.IsLord) continue;
            int v = h.GetSkillValue(skill);
            if (v > best) best = v;
        }
        return best;
    }
}
