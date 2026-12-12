using System;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A wanderer who leaves his clan goes home: his birth town, else the nearest town of his culture, else the nearest town (never one under siege); a prisoner leaves once he is free | gate: always
internal static class HeroCleanupUtility
{
    // False while his party is in a battle or siege: heroes are never moved then; the caller retries later.
    // False while he is a prisoner: he keeps his clan until he is free, because vanilla's AI reads the clan of every hero
    // prisoner without a null check (AiVisitSettlementBehavior.AiHourlyTick, 1.4.8 and 1.5.7).
    internal static bool CleanupHeroRoles(Hero hero)
    {
        if (hero == null) return false;
        if (hero.IsPrisoner || hero.PartyBelongedToAsPrisoner != null) return false;

        MobileParty party = hero.PartyBelongedTo;
        if (party != null && (party.MapEvent != null || party.SiegeEvent != null))
            return false;

        // Measured from where he is now, before he leaves his party.
        Settlement? home = FindHome(hero);

        RemoveFromGovernor(hero);
        RemoveFromParty(hero);
        RemoveCompanionStatus(hero);
        hero.BornSettlement ??= home;
        PlaceAtHome(hero, home);
        RemoveFromClan(hero);
        return true;
    }

    internal static Settlement? FindHome(Hero hero)
    {
        Settlement? born = hero.BornSettlement;
        if (born != null && born.IsTown && !born.IsUnderSiege) return born;

        CultureObject culture = hero.Culture;
        return NearestTown(hero, s => s.Culture == culture && !s.IsUnderSiege)
               ?? NearestTown(hero, s => !s.IsUnderSiege);
    }

    private static Settlement? NearestTown(Hero hero, Func<Settlement, bool> condition)
    {
        MobileParty? party = hero.PartyBelongedTo ?? hero.PartyBelongedToAsPrisoner?.MobileParty;
        if (party != null)
            return SettlementHelper.FindNearestTownToMobileParty(party, MobileParty.NavigationType.All, condition)?.Settlement;

        Settlement? from = hero.CurrentSettlement ?? hero.PartyBelongedToAsPrisoner?.Settlement ?? hero.BornSettlement;
        if (from != null)
            return SettlementHelper.FindNearestTownToSettlement(from, MobileParty.NavigationType.All, condition)?.Settlement;

        MBReadOnlyList<Town> towns = Town.AllTowns;
        for (int i = 0; i < towns.Count; i++)
        {
            if (condition(towns[i].Settlement)) return towns[i].Settlement;
        }
        return null;
    }

    private static void RemoveFromGovernor(Hero hero)
    {
        if (hero.GovernorOf != null)
        {
            ChangeGovernorAction.RemoveGovernorOf(hero);
        }
    }

    private static void RemoveFromParty(Hero hero)
    {
        if (hero.PartyBelongedTo == null)
            return;

        MobileParty party = hero.PartyBelongedTo;

        // Only a departing party leader takes his party out of its army; a rider just leaves the roster.
        if (party.Party.IsActive && party.Party.LeaderHero == hero)
        {
            if (party.Army?.LeaderParty == party)
                DisbandArmyAction.ApplyByUnknownReason(party.Army);
            party.Army = null;

            party.RemovePartyLeader();
            party.MemberRoster.RemoveTroop(hero.CharacterObject);

            if (party.MemberRoster.TotalManCount == 0)
                DestroyPartyAction.Apply(null, party);
            else
                DisbandPartyAction.StartDisband(party);
        }
        else if (party.IsActive)
        {
            party.MemberRoster.RemoveTroop(hero.CharacterObject);
        }
    }

    private static void RemoveCompanionStatus(Hero hero)
    {
        if (hero.CompanionOf == null) return;
        hero.CompanionOf = null; // RemoveCompanionAction.ApplyByFire raises OnCompanionRemoved → vanilla "has left your clan" popup
    }

    // Free heroes move into their home town. One just released or fugitive is moved the way vanilla moves him
    // (HeroSpawnCampaignBehavior.OnHeroDailyTick → TeleportHeroAction, which makes him active again).
    private static void PlaceAtHome(Hero hero, Settlement? home)
    {
        if (home == null || !hero.IsAlive) return;
        if (hero.PartyBelongedTo != null || hero.PartyBelongedToAsPrisoner != null) return;
        if (hero.IsReleased || hero.IsFugitive)
        {
            TeleportHeroAction.ApplyImmediateTeleportToSettlement(hero, home);
            return;
        }
        if (hero.CurrentSettlement == home) return;

        if (hero.CurrentSettlement != null)
            LeaveSettlementAction.ApplyForCharacterOnly(hero);
        EnterSettlementAction.ApplyForCharacterOnly(hero, home);
    }

    private static void RemoveFromClan(Hero hero) => hero.Clan = null;

    // Frees him the way vanilla frees a fired companion held prisoner (RemoveCompanionAction.ApplyByFire →
    // EndCaptivityAction.ApplyByEscape, which already runs with his clan cleared; same in 1.4.8 and 1.5.7).
    // True when he is free; false while his captor is in a battle or siege: the caller retries later.
    internal static bool TryReleasePrisoner(Hero hero)
    {
        PartyBase? captor = hero.PartyBelongedToAsPrisoner;
        if (captor == null && !hero.IsPrisoner) return true;
        if (captor != null && (captor.MapEvent != null || captor.SiegeEvent != null)) return false;

        EndCaptivityAction.ApplyByEscape(hero, null, showNotification: false);
        return true;
    }
}
