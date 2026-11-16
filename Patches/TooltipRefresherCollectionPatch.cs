using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: AI party roles shown in the party map tooltip | gate: setting:EnableAiPartyRoles | Postfix: appends a Roles section to vanilla's tooltip rows
[HarmonyPatch(typeof(TooltipRefresherCollection), nameof(TooltipRefresherCollection.RefreshMobilePartyTooltip))]
internal static class TooltipRefresherCollectionPatch
{
    private static TextObject? RoleName(PartyRole role) => role switch
    {
        PartyRole.Scout => Texts.RoleScout,
        PartyRole.Surgeon => Texts.RoleSurgeon,
        PartyRole.Engineer => Texts.RoleEngineer,
        PartyRole.Quartermaster => Texts.RoleQuartermaster,
        PartyRole.FirstMate => Texts.RoleFirstMate,
        PartyRole.Navigator => Texts.RoleNavigator,
        _ => null,
    };

    private static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, object[] args)
    {
        if (propertyBasedTooltipVM == null || args == null || args.Length == 0) return;
        if (args[0] is not MobileParty party || party.IsMainParty || party.IsInfoHidden) return;
        if (!ModSettings.EnableAiPartyRoles) return;
        Hero leader = party.LeaderHero;
        if (leader == null) return;

        PartyRole[] roles = AiPartyRoleBehavior.Roles;
        MBBindingList<TooltipProperty> list = propertyBasedTooltipVM.TooltipPropertyList;
        // Insert above the 2-row "hold key to extend" hint so it stays at the bottom.
        int at = propertyBasedTooltipVM.IsExtended ? list.Count : Math.Max(0, list.Count - Balance.PartyTooltip.ExtendHintRows);
        bool headerAdded = false;

        for (int i = 0; i < roles.Length; i++)
        {
            Hero holder = party.GetRoleHolder(roles[i]);
            if (holder == null || holder == leader || holder.PartyBelongedTo != party) continue;
            TextObject? name = RoleName(roles[i]);
            if (name == null) continue;

            if (!headerAdded)
            {
                list.Insert(at++, new TooltipProperty("", "", -1, false, TooltipProperty.TooltipPropertyFlags.None));
                list.Insert(at++, new TooltipProperty(Texts.TooltipRoles.ToString(), " ", 0, false, TooltipProperty.TooltipPropertyFlags.None));
                list.Insert(at++, new TooltipProperty("", "", 0, false, TooltipProperty.TooltipPropertyFlags.RundownSeperator));
                headerAdded = true;
            }
            list.Insert(at++, new TooltipProperty(name.ToString(), holder.Name.ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.None));
        }
    }
}
