using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Lords prefer hiring wanderers who fill a party role | gate: setting:EnableAiPartyRoles && setting:PreferRoleWanderers
// Hiring order: a wanderer who beats the party's best skill for a role goes first. Surgeon -> Quartermaster -> Scout -> Engineer.
internal static class RoleHireRanker
{
    private static readonly PartyRole[] Priority = [PartyRole.Surgeon, PartyRole.Quartermaster, PartyRole.Scout, PartyRole.Engineer];

    internal static int NoRole => Priority.Length;

    // Returns the pool index to try next. rank = priority of the first role he improves, NoRole if none (pool order kept).
    internal static int PickNext(List<Hero> pool, MobileParty party, int minSkill, bool allowNobles, out int rank)
    {
        rank = NoRole;
        int bestIndex = 0;
        int bestGain = 0;
        if (party?.MemberRoster == null || party.LeaderHero == null) return bestIndex;

        ClanMemberPartyRoleModel model = Campaign.Current.Models.ClanMemberPartyRoleModel;
        for (int i = 0; i < pool.Count; i++)
        {
            int r = Rank(pool[i], party, model, minSkill, allowNobles, out int gain);
            if (r < rank || (r == rank && gain > bestGain))
            {
                rank = r;
                bestGain = gain;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    private static int Rank(Hero wanderer, MobileParty party, ClanMemberPartyRoleModel model, int minSkill, bool allowNobles, out int gain)
    {
        for (int p = 0; p < Priority.Length; p++)
        {
            SkillObject skill = model.GetRelevantSkillForPartyRole(Priority[p]);
            if (skill == null) continue;
            int value = wanderer.GetSkillValue(skill);
            gain = value - BestInParty(party, skill, allowNobles);
            if (value >= minSkill && gain > 0) return p;
        }
        gain = 0;
        return NoRole;
    }

    private static int BestInParty(MobileParty party, SkillObject skill, bool allowNobles)
    {
        Hero leader = party.LeaderHero;
        TroopRoster roster = party.MemberRoster;
        int best = leader.GetSkillValue(skill);
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject ch = roster.GetCharacterAtIndex(i);
            Hero? h = ch?.IsHero == true ? ch.HeroObject : null;
            if (h == null || h == leader || h.IsChild) continue;
            if (!allowNobles && h.IsLord) continue;
            int v = h.GetSkillValue(skill);
            if (v > best) best = v;
        }
        return best;
    }
}
