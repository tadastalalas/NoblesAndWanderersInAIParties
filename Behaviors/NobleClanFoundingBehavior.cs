using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A lord of the player's clan who is not the player's family can found his own clan through vanilla's "I wish to reward you for your services"; his spouse and descendants in the player's clan go with him, a spouse who is a companion of the player becomes a noble, and the player's clan members in the parties that leave return to the main party | gate: always (any clan vanilla creates for a former companion of the player)
public sealed class NobleClanFoundingBehavior : CampaignBehaviorBase
{
    public override void RegisterEvents() =>
        CampaignEvents.OnClanCreatedEvent.AddNonSerializedListener(this, OnClanCreated);

    public override void SyncData(IDataStore dataStore) { }

    // Clan.CreateCompanionToLordClan fires it after the founder joined the new clan and got the fief, before vanilla
    // hands his own party to the new clan or takes him out of the main party.
    private static void OnClanCreated(Clan clan, bool isCompanion)
    {
        Hero? founder = clan?.Leader;
        if (!isCompanion || clan == null || founder == null) return;
        try
        {
            MoveHousehold(founder, clan);
        }
        catch (Exception e)
        {
            WipLog.Error($"Error moving {founder.Name}'s household to {clan.Name}", e);
        }
    }

    private static void MoveHousehold(Hero founder, Clan clan)
    {
        List<MobileParty> leavingParties = [];
        MobileParty? founderParty = GetLedParty(founder);
        if (founderParty != null) leavingParties.Add(founderParty);

        List<Hero> household = [];
        List<MobileParty> householdParties = [];
        List<Hero> candidates = NobleClanRules.GetHousehold(founder);
        for (int i = 0; i < candidates.Count; i++)
        {
            Hero h = candidates[i];
            MobileParty? led = GetLedParty(h);
            // A caravan stays with the player's clan, and so does its leader.
            if (led != null && led.IsCaravan) continue;
            household.Add(h);
            if (led == null) continue;
            householdParties.Add(led);
            leavingParties.Add(led);
        }

        Settlement? home = GetHome(clan);
        for (int i = 0; i < household.Count; i++)
            MoveHero(household[i], clan, home, leavingParties);

        for (int i = 0; i < householdParties.Count; i++)
        {
            householdParties[i].ActualClan = clan;
            householdParties[i].Party.SetVisualAsDirty();
        }

        for (int i = 0; i < leavingParties.Count; i++)
            SendPlayerClanToMainParty(leavingParties[i]);

        if (WipLog.IsDebugEnabled && household.Count > 0)
            WipLog.Debug($"{household.Count} of {founder.Name}'s household joined his new clan {clan.Name}.");
    }

    // A member of a party that stays with the player's clan (the main party included) is left in the new clan's fief.
    private static void MoveHero(Hero hero, Clan clan, Settlement? home, List<MobileParty> leavingParties)
    {
        if (hero.GovernorOf != null) ChangeGovernorAction.RemoveGovernorOf(hero);

        MobileParty? party = hero.PartyBelongedTo;
        if (party != null && !leavingParties.Contains(party))
        {
            party.MemberRoster.AddToCounts(hero.CharacterObject, -1);
            LocationComplex.Current?.RemoveCharacterIfExists(hero);
            PlayerEncounter.LocationEncounter?.RemoveAccompanyingCharacter(hero);
            if (home != null) EnterSettlementAction.ApplyForCharacterOnly(hero, home);
        }

        if (hero.IsPlayerCompanion)
        {
            // As the game does it with the founder.
            HeroCleanupUtility.AbandonAlleys(hero);
            RemoveCompanionAction.ApplyByByTurningToLord(Clan.PlayerClan, hero);
            hero.SetNewOccupation(Occupation.Lord);
        }
        hero.Clan = clan;
    }

    // Companions and lords of the player's clan riding in a party that leaves; the leader leaves with it.
    private static void SendPlayerClanToMainParty(MobileParty party)
    {
        List<Hero> stays = [];
        TroopRoster roster = party.MemberRoster;
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject c = roster.GetCharacterAtIndex(i);
            Hero? h = c.IsHero ? c.HeroObject : null;
            if (h != null && h != party.LeaderHero && h.Clan == Clan.PlayerClan) stays.Add(h);
        }

        for (int i = 0; i < stays.Count; i++)
            AddHeroToPartyAction.Apply(stays[i], MobileParty.MainParty);
    }

    // His own party; the main party never leaves.
    private static MobileParty? GetLedParty(Hero hero)
    {
        MobileParty? party = hero.PartyBelongedTo;
        return party != null && party != MobileParty.MainParty && party.LeaderHero == hero ? party : null;
    }

    private static Settlement? GetHome(Clan clan)
    {
        if (clan.HomeSettlement != null) return clan.HomeSettlement;
        return clan.Fiefs.Count > 0 ? clan.Fiefs[0].Settlement : null;
    }
}
