using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.Diagnostics;

// Daily count of AI fiefs without a governor, and why, and of the war parties of managed AI clans (how many a hired wanderer leads, armies led by one: always 0). Debug logging only.
internal static class GovernorCensus
{
    internal static void LogDaily()
    {
        if (!WipLog.IsDebugEnabled) return;

        int fiefs = 0, away = 0, empty = 0, travelling = 0, free = 0, riding = 0, noLord = 0, wanderer = 0, wandererGovernors = 0;
        foreach (Town town in Town.AllFiefs)
        {
            Clan clan = town.OwnerClan;
            if (!ClanRules.IsAi(clan)) continue;
            fiefs++;

            if (town.Governor != null)
            {
                if (town.Governor.IsWanderer) wandererGovernors++;
                if (town.Governor.CurrentSettlement != town.Settlement) away++;
                continue;
            }

            empty++;
            if (ClanRules.CountWanderers(clan) > 0) wanderer++;

            bool anyTravelling = false, anyFree = false, anyRiding = false;
            foreach (Hero h in clan.AliveLords)
            {
                if (h.IsTraveling) anyTravelling = true;
                else if (h.GovernorOf == null && Campaign.Current.Models.ClanPoliticsModel.CanHeroBeGovernor(h))
                {
                    if (h.PartyBelongedTo == null) anyFree = true;
                    else anyRiding = true;
                }
            }

            if (anyTravelling) travelling++;
            else if (anyFree) free++;
            else if (anyRiding) riding++;
            else noLord++;
        }

        int clans = 0, warParties = 0, clansWithoutParty = 0, wandererParties = 0, wandererArmies = 0;
        foreach (Clan clan in Clan.All)
        {
            if (!ClanRules.IsManaged(clan)) continue;
            clans++;
            warParties += clan.WarPartyComponents.Count;
            if (clan.WarPartyComponents.Count == 0) clansWithoutParty++;
            for (int i = 0; i < clan.WarPartyComponents.Count; i++)
            {
                MobileParty? party = clan.WarPartyComponents[i].MobileParty;
                if (party == null || !ClanRules.IsHiredAiWanderer(party.LeaderHero)) continue;
                wandererParties++;
                if (party.Army?.LeaderParty == party) wandererArmies++;
            }
        }

        WipLog.Debug($"[Governors] day={(int)CampaignTime.Now.ToDays} aiGovernors={ModSettings.AiGovernors} noblesParty={ModSettings.NoblesParty} fiefs={fiefs} away={away} wandererGovernors={wandererGovernors} "
                     + $"empty={empty} (travelling={travelling} free={free} riding={riding} noLord={noLord}) emptyWithWanderer={wanderer} "
                     + $"clans={clans} warParties={warParties} clansWithoutParty={clansWithoutParty} "
                     + $"wandererPartyLeaders={ModSettings.WandererPartyLeaders} wandererParties={wandererParties} wandererArmies={wandererArmies}");
    }
}