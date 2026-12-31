using System;
using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Extensions;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A wanderer who leaves his clan goes home: where his free spouse waits, else his birth town, else the nearest town of his culture, else the nearest town (never one under siege); a prisoner leaves once he is free. For a companion of the player the game is told as if a quest ended his service: message, quests, party roles, town scene; one who runs an alley waits until the player names another leader, at most as long as the game keeps an alley whose leader died, then the alley is given up | gate: always
internal static class HeroCleanupUtility
{
    // The companion of the player we take out of the clan right now: the game's CompanionRemoved event is ours, not a dismissal.
    internal static Hero? Releasing { get; private set; }

    // Asks only, changes nothing.
    // False while his party is in a battle or siege: heroes are never moved then; the caller retries later.
    // False while he is a prisoner: he keeps his clan until he is free, because vanilla's AI reads the clan of every hero
    // prisoner without a null check (AiVisitSettlementBehavior.AiHourlyTick, 1.5.7).
    // False while he travels to a post: vanilla would still make him governor when he arrives, without a clan by then.
    // False while the party he leads is in an army or on the open sea: he hands it over later.
    // False while he solves an issue for the player (the game still counts on him) or is a hostage of Bellum Civile.
    // clanDestroyed: vanilla destroys the party right after, so nobody takes it over and it may be anywhere.
    internal static bool CanLeaveNow(Hero hero, bool clanDestroyed = false)
    {
        if (hero == null) return false;
        if (hero.IsPrisoner || hero.PartyBelongedToAsPrisoner != null) return false;
        if (hero.IsTraveling) return false;
        if (IsSolvingIssue(hero) || BellumCompat.IsHostage(hero)) return false;

        MobileParty party = hero.PartyBelongedTo;
        if (party != null && (party.MapEvent != null || party.SiegeEvent != null))
            return false;
        if (party != null && !clanDestroyed && party.LeaderHero == hero
            && (party.Army != null || (party.IsCurrentlyAtSea && party.CurrentSettlement == null)))
            return false;
        return true;
    }

    // Takes him out of everything and sends him home. False: he can't leave now, nothing has changed.
    internal static bool CleanupHeroRoles(Hero hero, bool clanDestroyed = false)
    {
        if (!CanLeaveNow(hero, clanDestroyed)) return false;

        // Measured from where he is now, before he leaves his party.
        Settlement? home = FindHome(hero);

        RemoveFromGovernor(hero);
        RemoveFromParty(hero, clanDestroyed);
        if (hero.IsPlayerCompanion) RemoveFromPlayerClan(hero);
        else hero.CompanionOf = null;
        hero.BornSettlement ??= home;
        PlaceAtHome(hero, home);
        RemoveFromClan(hero);
        return true;
    }

    internal static Settlement? FindHome(Hero hero)
    {
        Settlement? partnerTown = Households.GetTownOfFreeSpouse(hero);
        if (partnerTown != null) return partnerTown;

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

    // The parts of RemoveCompanionAction (1.5.7) a companion of the player needs. Not the action itself: ApplyByFire resets his gear,
    // and in a town CompanionDismissCampaignBehavior reads the conversation agent, which crashes without a conversation. A fugitive,
    // because HeroSpawnCampaignBehavior sends any other removed companion to a fief of its choice; PlaceAtHome makes him active again.
    private static void RemoveFromPlayerClan(Hero hero)
    {
        AbandonAlleys(hero);
        hero.CompanionOf = null;
        MakeHeroFugitiveAction.Apply(hero);

        Releasing = hero;
        try
        {
            CampaignEventDispatcher.Instance.OnCompanionRemoved(hero, RemoveCompanionAction.RemoveCompanionDetail.AfterQuest);
        }
        catch (Exception e)
        {
            WipLog.Error($"A listener failed when {hero.Name} left the player's clan", e);
        }
        finally
        {
            Releasing = null;
        }

        TextObject message = new(VanillaIds.CompanionLeftText);
        message.SetCharacterProperties("COMPANION", hero.CharacterObject);
        MBInformationManager.AddQuickInformation(message, 0, null, null, VanillaIds.RelationSound);
    }

    // The game frees an alley only from a dead leader (AlleyCampaignBehavior); one who left would run it for the player for good.
    internal static void AbandonAlleys(Hero hero)
    {
        IAlleyCampaignBehavior? alleys = Campaign.Current.GetCampaignBehavior<IAlleyCampaignBehavior>();
        List<Alley> run = GetAlleysRunBy(hero);
        for (int i = 0; i < run.Count; i++)
            alleys?.AbandonAlleyFromClanMenu(run[i]);
    }

    // A companion of the player who runs an alley for him.
    internal static bool RunsPlayerAlley(Hero hero) =>
        hero.IsPlayerCompanion && Campaign.Current.GetCampaignBehavior<IAlleyCampaignBehavior>()?.IsHeroAlleyLeaderOfAnyPlayerAlley(hero) == true;

    // The game's own notice on the map for an alley whose leader died: a click opens the clan screen, where the player names another one.
    internal static void NotifyAlleyWithoutLeader(Hero hero)
    {
        List<Alley> run = GetAlleysRunBy(hero);
        for (int i = 0; i < run.Count; i++)
            Campaign.Current.CampaignInformationManager.NewMapNoticeAdded(new AlleyLeaderDiedMapNotification(run[i], new TextObject(VanillaIds.AlleyWithoutLeaderText)));
    }

    private static List<Alley> GetAlleysRunBy(Hero hero)
    {
        List<Alley> run = [];
        IAlleyCampaignBehavior? alleys = Campaign.Current.GetCampaignBehavior<IAlleyCampaignBehavior>();
        if (alleys == null) return run;

        List<Alley> owned = new(Hero.MainHero.OwnedAlleys);
        for (int i = 0; i < owned.Count; i++)
        {
            if (alleys.GetAssignedClanMemberOfAlley(owned[i]) == hero) run.Add(owned[i]);
        }
        return run;
    }

    internal static bool IsSolvingIssue(Hero hero)
    {
        foreach (Hero solver in Campaign.Current.IssueManager.IssueSolvingCompanionList)
        {
            if (solver == hero) return true;
        }
        return false;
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
    // EndCaptivityAction.ApplyByEscape, which already runs with his clan cleared; 1.5.7).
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
