using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.Core;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Starting wanderers: on a new campaign, AI kingdom lord parties get free new wanderers (ruling clan, then tier/renown order; clan companion limit, party share and Eligible Wanderer Gender respected) | gate: setting:StartingWanderersPerParty (default 0 = off) | runs once on the first hourly tick, when every lord party exists
internal sealed class StartingWanderersService
{
    private readonly EquipmentService _equipmentService;

    // Not saved: a save made before the first hourly tick simply skips the feature.
    private bool _pending;

    internal StartingWanderersService(EquipmentService equipmentService)
    {
        _equipmentService = equipmentService;
    }

    internal void OnNewGameCreated(CampaignGameStarter starter) => _pending = true;

    internal void OnHourlyTick()
    {
        if (!_pending)
            return;

        _pending = false;
        try
        {
            if (ModSettings.StartingWanderersPerParty > 0)
                GiveStartingWanderers();
        }
        catch (Exception e)
        {
            WipLog.Error("Error giving starting wanderers", e);
        }
    }

    private void GiveStartingWanderers()
    {
        int total = 0;
        foreach (Kingdom kingdom in Kingdom.All)
        {
            if (kingdom.IsEliminated)
                continue;

            foreach (Clan clan in GetOrderedClans(kingdom))
                total += FillClan(clan);
        }

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Starting wanderers: {total} created.");
    }

    // Ruling clan first, then tier descending, renown descending.
    private static List<Clan> GetOrderedClans(Kingdom kingdom)
    {
        List<Clan> clans = [];
        foreach (Clan clan in kingdom.Clans)
        {
            if (IsEligibleClan(clan))
                clans.Add(clan);
        }

        Clan ruling = kingdom.RulingClan;
        clans.Sort((a, b) =>
        {
            if (a == b) return 0;
            if (a == ruling) return -1;
            if (b == ruling) return 1;
            int byTier = b.Tier.CompareTo(a.Tier);
            return byTier != 0 ? byTier : b.Renown.CompareTo(a.Renown);
        });
        return clans;
    }

    private static bool IsEligibleClan(Clan clan) =>
        clan != null && clan != Clan.PlayerClan && clan.Leader != null
        && !clan.IsEliminated && !clan.IsBanditFaction && !clan.IsMinorFaction && !clan.IsUnderMercenaryService;

    private int FillClan(Clan clan)
    {
        int max = clan.CompanionLimit;
        int count = ClanRules.CountWanderers(clan);

        int perParty = ModSettings.StartingWanderersPerParty;
        int created = 0;
        foreach (MobileParty party in GetOrderedParties(clan))
        {
            for (int i = 0; i < perParty; i++)
            {
                if (count >= max) return created;
                if (!PartyShare.HasRoom(party, clan)) break;
                if (!TryAddNewWanderer(clan, party)) return created; // no template left: stop for this clan
                count++;
                created++;
            }
        }
        return created;
    }

    // Clan leader's party first, then the other lord parties by size, largest first.
    private static List<MobileParty> GetOrderedParties(Clan clan)
    {
        MobileParty? leaderParty = null;
        List<MobileParty> others = [];
        foreach (WarPartyComponent component in clan.WarPartyComponents)
        {
            MobileParty party = component.MobileParty;
            if (party == null || !party.IsActive || !party.IsLordParty || party.LeaderHero?.Clan != clan)
                continue;

            if (party.LeaderHero == clan.Leader) leaderParty = party;
            else others.Add(party);
        }

        List<MobileParty> ordered = [];
        if (leaderParty != null)
            ordered.Add(leaderParty);
        if (ModSettings.StartingWanderersLeaderOnly)
            return ordered;

        others.Sort((a, b) => b.MemberRoster.TotalManCount.CompareTo(a.MemberRoster.TotalManCount));
        ordered.AddRange(others);
        return ordered;
    }

    // Party size limit is ignored on purpose: starting wanderers always join. The party leader pays the contract renewals.
    private bool TryAddNewWanderer(Clan clan, MobileParty party)
    {
        CultureObject? culture = ModSettings.SameCulture ? clan.Culture : null;
        CharacterObject? template = WandererFactory.SelectTemplate(culture, ModSettings.TavernUniqueWanderers, mainCulturesOnly: true,
            gender: ModSettings.PartyGenderWanderer);
        if (template == null)
        {
            if (WipLog.IsDebugEnabled) WipLog.Debug($"Starting wanderers: no template left for {clan.Name}.");
            return false;
        }

        Hero? wanderer = WandererFactory.Create(template, clan.HomeSettlement);
        if (wanderer == null)
            return false;

        AddCompanionAction.Apply(clan, wanderer);
        AddHeroToPartyAction.Apply(wanderer, party, showNotification: false);
        wanderer.UpdateHomeSettlement();
        ServiceRecordsBehavior.Instance?.StartContract(wanderer, party.LeaderHero ?? clan.Leader);

        if (ModSettings.TroopKit)
            _equipmentService.GiveTroopKit(wanderer, clan, payOldGear: false);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Starting wanderer {wanderer.Name} ({template.Culture?.Name}) joined {party.Name} of {clan.Name}.");
        return true;
    }
}
