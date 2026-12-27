using System;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Compat;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A wanderer who leaves his clan goes home: his birth town, else the nearest town of his culture, else the nearest town (never one under siege); a prisoner leaves once he is free | gate: always
internal static class HeroCleanupUtility
{
    // False while his party is in a battle or siege: heroes are never moved then; the caller retries later.
    // False while he is a prisoner: he keeps his clan until he is free, because vanilla's AI reads the clan of every hero
    // prisoner without a null check (AiVisitSettlementBehavior.AiHourlyTick, 1.4.8 and 1.5.7).
    // False while he travels to a post: vanilla would still make him governor when he arrives, without a clan by then.
    // False while the party he leads is in an army or on the open sea: he hands it over later.
    // clanDestroyed: vanilla destroys the party right after, so nobody takes it over and it may be anywhere.
    internal static bool CleanupHeroRoles(Hero hero, bool clanDestroyed = false)
    {
        if (hero == null) return false;
        if (hero.IsPrisoner || hero.PartyBelongedToAsPrisoner != null) return false;
        if (hero.IsTraveling) return false;

        MobileParty party = hero.PartyBelongedTo;
        if (party != null && (party.MapEvent != null || party.SiegeEvent != null))
            return false;
        if (party != null && !clanDestroyed && party.LeaderHero == hero
            && (party.Army != null || (party.IsCurrentlyAtSea && party.CurrentSettlement == null)))
            return false;

        // Measured from where he is now, before he leaves his party.
        Settlement? home = FindHome(hero);

        RemoveFromGovernor(hero);
        RemoveFromParty(hero, clanDestroyed);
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

    private static void RemoveFromParty(Hero hero, bool clanDestroyed)
    {
        if (hero.PartyBelongedTo == null)
            return;

        MobileParty party = hero.PartyBelongedTo;

        // A leader hands the party to the best hero of his clan in it. Nobody: the party disbands, unless
        // DisbandPartyCampaignBehaviorPatch sends a new leader. A rider just leaves the roster.
        if (party.Party.IsActive && party.Party.LeaderHero == hero)
        {
            Hero? successor = clanDestroyed ? null : WandererLeaders.FindSuccessorInParty(party, hero);
            if (successor != null && (!ClanRules.IsHiredAiWanderer(successor) || BellumCompat.TrySupport(successor)))
            {
                party.ChangePartyLeader(successor);
                party.MemberRoster.RemoveTroop(hero.CharacterObject);
                if (WipLog.IsDebugEnabled) WipLog.Debug($"{hero.Name} leaves {party.StringId}; {successor.Name} takes over.");
                return;
            }

            party.RemovePartyLeader();
            party.MemberRoster.RemoveTroop(hero.CharacterObject);
            if (clanDestroyed) return;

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
    // True when he is free; false while his captor is in a battle or siege: the caller retries later. One without a clan doesn't
    // wait: vanilla's AI also runs for a besieger and for the leader of a raid or assault, and crashes on him. Only the player's
    // own battle is never touched.
    internal static bool TryReleasePrisoner(Hero hero)
    {
        PartyBase? captor = hero.PartyBelongedToAsPrisoner;
        if (captor == null && !hero.IsPrisoner) return true;
        if (captor?.MapEvent?.IsPlayerMapEvent == true) return false;
        if (hero.Clan != null && captor != null && (captor.MapEvent != null || captor.SiegeEvent != null)) return false;

        EndCaptivityAction.ApplyByEscape(hero, null, showNotification: false);
        return true;
    }
}
