using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// Party role names for tooltips and the encyclopedia: who holds a role (the leader holds every role nobody else was given).
internal static class PartyRoleText
{
    internal static TextObject? RoleName(PartyRole role) => role switch
    {
        PartyRole.Scout => Texts.RoleScout,
        PartyRole.Surgeon => Texts.RoleSurgeon,
        PartyRole.Engineer => Texts.RoleEngineer,
        PartyRole.Quartermaster => Texts.RoleQuartermaster,
        PartyRole.FirstMate => Texts.RoleFirstMate,
        PartyRole.Navigator => Texts.RoleNavigator,
        _ => null,
    };

    // Names of the roles the hero effectively holds in the party, in AiPartyRoleBehavior.Roles order.
    internal static List<TextObject> HeldRoleNames(MobileParty party, Hero hero)
    {
        List<TextObject> names = [];
        PartyRole[] roles = AiPartyRoleBehavior.Roles;
        for (int i = 0; i < roles.Length; i++)
        {
            if (party.GetEffectiveRoleHolder(roles[i]) != hero) continue;
            TextObject? name = RoleName(roles[i]);
            if (name != null) names.Add(name);
        }
        return names;
    }

    internal static TextObject Join(List<TextObject> names)
    {
        if (names.Count == 0) return TextObject.GetEmpty();
        TextObject list = names[0];
        for (int i = 1; i < names.Count; i++)
            list = Texts.JoinList(list, names[i]);
        return list;
    }
}
