using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI lords give party roles (scout, surgeon, engineer, quartermaster, ...) to their most skilled heroes | gate: setting:EnableAiPartyRoles
public sealed class AiPartyRoleBehavior : CampaignBehaviorBase
{
    private static PartyRole[] _roles = [];
    private static SkillObject[] _skills = [];
    private static Hero[] _chosen = [];
    private static int _cap = Balance.AiPartyRoles.DefaultRolesPerHero;
    internal static PartyRole[] Roles => _roles;

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        CampaignEvents.OnHeroJoinedPartyEvent.AddNonSerializedListener(this, OnHeroJoinedParty);
        CampaignEvents.DailyTickHeroEvent.AddNonSerializedListener(this, OnDailyTickHero);
    }

    public override void SyncData(IDataStore dataStore) { }

    // Roles/skills come from the model so DLC roles (FirstMate/Navigator) are picked up only when present.
    private static void OnSessionLaunched(CampaignGameStarter starter)
    {
        ClanMemberPartyRoleModel model = Campaign.Current.Models.ClanMemberPartyRoleModel;
        List<PartyRole> roles = [];
        List<SkillObject> skills = [];
        foreach (PartyRole role in model.GetAssignablePartyRoles())
        {
            SkillObject skill = model.GetRelevantSkillForPartyRole(role);
            if (skill == null) continue;
            roles.Add(role);
            skills.Add(skill);
        }
        _roles = [.. roles];
        _skills = [.. skills];
        _chosen = new Hero[_roles.Length];
        _cap = model.MaximumPartyRoleAssignmentCount;
    }

    private static void OnHeroJoinedParty(Hero hero, MobileParty party)
    {
        if (ModSettings.EnableAiPartyRoles && ModSettings.AiRolesAssignOnJoin) TryAssign(party);
    }

    private static void OnDailyTickHero(Hero hero)
    {
        if (!ModSettings.EnableAiPartyRoles) return;
        int interval = ModSettings.AiRolesReassignIntervalDays;
        if (interval <= 0) return;
        if ((int)CampaignTime.Now.ToDays % interval != 0) return;
        MobileParty party = hero?.PartyBelongedTo;
        if (party != null && hero != party.LeaderHero) TryAssign(party);
    }

    private static void TryAssign(MobileParty party)
    {
        if (party == null || party.IsMainParty || !party.IsActive) return;
        TroopRoster roster = party.MemberRoster;
        Hero leader = party.LeaderHero;
        if (roster == null || leader == null || roster.TotalHeroes < Balance.AiPartyRoles.MinPartyHeroes) return;

        bool allowNobles = ModSettings.AiRolesAllowNobles;
        int minSkill = ModSettings.AiRolesMinSkill;
        for (int r = 0; r < _roles.Length; r++)
        {
            Hero best = Pick(roster, leader, _skills[r], r, allowNobles, minSkill);
            _chosen[r] = best;

            Hero current = party.GetRoleHolder(_roles[r]);
            if (current == null || current.PartyBelongedTo != party) current = leader;
            if (current != best) SetRole(party, _roles[r], best);
        }
    }

    private static Hero Pick(TroopRoster roster, Hero leader, SkillObject skill, int decided, bool allowNobles, int minSkill)
    {
        Hero best = leader;
        int bestValue = leader.GetSkillValue(skill);
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject ch = roster.GetCharacterAtIndex(i);
            if (ch == null || !ch.IsHero) continue;
            Hero h = ch.HeroObject;
            if (h == null || h == leader || h.IsChild) continue;
            if (!allowNobles && h.IsLord) continue;

            int used = 0;
            for (int k = 0; k < decided; k++) if (_chosen[k] == h) used++;
            if (used >= _cap) continue;

            int v = h.GetSkillValue(skill);
            if (v < minSkill) continue;
            if (v > bestValue) { bestValue = v; best = h; }
        }
        return best;
    }

    private static void SetRole(MobileParty party, PartyRole role, Hero hero)
    {
        switch (role)
        {
            case PartyRole.Scout: party.SetPartyScout(hero); break;
            case PartyRole.Surgeon: party.SetPartySurgeon(hero); break;
            case PartyRole.Engineer: party.SetPartyEngineer(hero); break;
            case PartyRole.Quartermaster: party.SetPartyQuartermaster(hero); break;
            case PartyRole.FirstMate: party.SetPartyFirstMate(hero); break;
            case PartyRole.Navigator: party.SetPartyNavigator(hero); break;
        }
    }
}
