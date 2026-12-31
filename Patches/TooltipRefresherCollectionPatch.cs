using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;
using WanderersInParties.UI;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Party roles shown in the party map tooltip, one row per role given to another hero, the leader's roles collapsed into one "All roles" / "Other roles" row | gate: setting:EnableAiPartyRoles | Postfix: appends a Roles section to vanilla's tooltip rows
[HarmonyPatch(typeof(TooltipRefresherCollection), nameof(TooltipRefresherCollection.RefreshMobilePartyTooltip))]
internal static class TooltipRefresherCollectionPatch
{
    private static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, object[] args)
    {
        if (propertyBasedTooltipVM == null || args == null || args.Length == 0) return;
        if (args[0] is not MobileParty party || party.IsMainParty || party.IsInfoHidden) return;
        if (!ModSettings.EnableAiPartyRoles) return;
        if (party.LeaderHero == null) return;

        PartyRole[] roles = AiPartyRoleBehavior.Roles;
        MBBindingList<TooltipProperty> list = propertyBasedTooltipVM.TooltipPropertyList;
        // Insert above the 2-row "hold key to extend" hint so it stays at the bottom.
        int at = propertyBasedTooltipVM.IsExtended ? list.Count : Math.Max(0, list.Count - Balance.PartyTooltip.ExtendHintRows);
        Hero leader = party.LeaderHero;
        bool headerAdded = false;
        bool leaderHoldsAny = false;
        bool delegatedAny = false;

        for (int i = 0; i < roles.Length; i++)
        {
            Hero holder = party.GetEffectiveRoleHolder(roles[i]);
            if (holder == null) continue;
            TextObject? name = PartyRoleText.RoleName(roles[i]);
            if (name == null) continue;
            // The leader's roles are collapsed into one row after the delegated ones.
            if (holder == leader) { leaderHoldsAny = true; continue; }

            AddHeader(list, ref at, ref headerAdded);
            list.Insert(at++, new TooltipProperty(name.ToString(), holder.Name.ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.None));
            delegatedAny = true;
        }

        if (!leaderHoldsAny) return;
        AddHeader(list, ref at, ref headerAdded);
        TextObject label = delegatedAny ? Texts.OtherRoles : Texts.AllRoles;
        list.Insert(at++, new TooltipProperty(label.ToString(), leader.Name.ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.None));
    }

    private static void AddHeader(MBBindingList<TooltipProperty> list, ref int at, ref bool headerAdded)
    {
        if (headerAdded) return;
        list.Insert(at++, new TooltipProperty("", "", -1, false, TooltipProperty.TooltipPropertyFlags.None));
        list.Insert(at++, new TooltipProperty(Texts.TooltipRoles.ToString(), " ", 0, false, TooltipProperty.TooltipPropertyFlags.None));
        list.Insert(at++, new TooltipProperty("", "", 0, false, TooltipProperty.TooltipPropertyFlags.RundownSeperator));
        headerAdded = true;
    }
}

// WIP-FEATURE: Hero tooltip tells to whom a wanderer is married | gate: always (player knows his details or stands in the same settlement)
// WIP-FEATURE: Hero tooltip (clan page, encyclopedia, nameplates) shows the party the hero rides in and his roles there | gate: always (hero alive in a party, player knows his details) | Postfix: appends Party and Role rows to vanilla's hero tooltip
[HarmonyPatch(typeof(TooltipRefresherCollection), nameof(TooltipRefresherCollection.RefreshHeroTooltip))]
internal static class TooltipRefresherCollectionRefreshHeroTooltipPatch
{
    private static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, object[] args)
    {
        if (propertyBasedTooltipVM == null || args == null || args.Length == 0) return;
        if (args[0] is not Hero hero || !hero.IsAlive || Campaign.Current == null) return;
        bool isKnown = Campaign.Current.Models.InformationRestrictionModel.DoesPlayerKnowDetailsOf(hero);
        Settlement? settlement = hero.CurrentSettlement;
        if ((isKnown || (settlement != null && settlement == Hero.MainHero?.CurrentSettlement)) && CoupleMarks.GetText(hero) is TextObject married)
            propertyBasedTooltipVM.AddProperty("", married.ToString(), 0, TooltipProperty.TooltipPropertyFlags.MultiLine);

        MobileParty? party = hero.PartyBelongedTo;
        if (party == null || !isKnown) return;

        List<TextObject> roles = [];
        if (party.LeaderHero == hero) roles.Add(Texts.RoleLeader);
        roles.AddRange(PartyRoleText.HeldRoleNames(party, hero));
        if (roles.Count == 0) roles.Add(Texts.RoleFighter);

        propertyBasedTooltipVM.AddProperty(Texts.TooltipParty.ToString(), party.Name.ToString());
        propertyBasedTooltipVM.AddProperty(Texts.TooltipRole.ToString(), PartyRoleText.Join(roles).ToString());
    }
}
