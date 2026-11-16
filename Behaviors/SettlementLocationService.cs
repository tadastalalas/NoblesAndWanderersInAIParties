using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Heroes travelling in AI parties appear in the settlement scene (tavern / lord's hall / village center) while the player is there | gate: always
internal sealed class SettlementLocationService
{
    public void OnSettlementEntered(MobileParty mobileParty, Settlement settlement, Hero hero)
    {
        if (LocationComplex.Current == null || PlayerEncounter.LocationEncounter == null)
            return;

        if (mobileParty == null)
            return;

        if (mobileParty == MobileParty.MainParty)
        {
            AddOtherPartiesHeroesFromSettlement(settlement);
            return;
        }

        if (MobileParty.MainParty.CurrentSettlement == settlement
            && mobileParty != MobileParty.MainParty
            && (settlement.IsFortification || settlement.IsVillage))
        {
            AddOtherPartiesHeroesToSettlement(mobileParty, settlement);
        }
    }

    public void OnSettlementLeft(MobileParty mobileParty, Settlement settlement)
    {
        if (mobileParty == null
            || mobileParty == MobileParty.MainParty
            || MobileParty.MainParty.CurrentSettlement != settlement
            || LocationComplex.Current == null)
        {
            return;
        }

        Hero? leaderHero = mobileParty.LeaderHero;
        List<TroopRosterElement> roster = new(mobileParty.MemberRoster.GetTroopRoster());

        for (int i = 0; i < roster.Count; i++)
        {
            TroopRosterElement troopElement = roster[i];
            if (!troopElement.Character.IsHero)
                continue;

            Hero hero = troopElement.Character.HeroObject;

            if (!ShouldRemoveHeroFromLocation(hero, leaderHero, mobileParty))
                continue;

            Location? location = LocationComplex.Current.GetLocationOfCharacter(hero);
            location?.RemoveCharacter(hero);
        }
    }

    private static bool ShouldRemoveHeroFromLocation(Hero hero, Hero? leaderHero, MobileParty party)
    {
        if (hero == null || hero == leaderHero || hero == Hero.MainHero)
            return false;

        if (!hero.IsAlive || !hero.IsActive)
            return false;

        if (hero.PartyBelongedToAsPrisoner != null)
            return false;

        if (hero.PartyBelongedTo != party)
            return false;

        return true;
    }

    private static void AddOtherPartiesHeroesFromSettlement(Settlement settlement)
    {
        WipLog.Debug("AddOtherPartiesHeroes fired");

        if (settlement == null) return;

        foreach (MobileParty party in settlement.Parties)
        {
            if (party == MobileParty.MainParty) continue;
            if (party.IsGarrison || party.IsMilitia || party.IsVillager || party.IsCaravan || party.IsBandit) continue;
            if (party.MapFaction != null && settlement.MapFaction != null && party.MapFaction.IsAtWarWith(settlement.MapFaction)) continue;
            AddPartyHeroesToLocation(party, settlement);
        }
    }

    private static void AddOtherPartiesHeroesToSettlement(MobileParty party, Settlement settlement)
    {
        if (party?.LeaderHero == null || party.LeaderHero == Hero.MainHero || settlement == null) return;
        AddPartyHeroesToLocation(party, settlement);
    }

    private static void AddPartyHeroesToLocation(MobileParty party, Settlement settlement)
    {
        Hero? leaderHero = party.LeaderHero;
        List<TroopRosterElement> roster = new(party.MemberRoster.GetTroopRoster());

        for (int i = 0; i < roster.Count; i++)
        {
            TroopRosterElement troopElement = roster[i];
            if (!troopElement.Character.IsHero)
                continue;

            Hero hero = troopElement.Character.HeroObject;

            if (!ShouldAddHeroToLocation(hero, leaderHero, party))
                continue;

            TryAddHeroToSettlementLocation(hero, party, settlement);
        }
    }

    private static bool ShouldAddHeroToLocation(Hero hero, Hero? leaderHero, MobileParty party)
    {
        if (hero == null || hero == leaderHero || hero == Hero.MainHero)
            return false;

        if (!hero.IsAlive || !hero.IsActive)
            return false;

        if (hero.PartyBelongedToAsPrisoner != null)
            return false;

        if (hero.PartyBelongedTo != party)
            return false;

        return true;
    }

    private static void TryAddHeroToSettlementLocation(Hero hero, MobileParty party, Settlement settlement)
    {
        if (LocationComplex.Current.GetLocationOfCharacter(hero) != null)
            return; // both entry events can fire for the same hero

        Tuple<string, Monster> actionSetAndMonster = GetActionSetAndMonster(hero.CharacterObject);
        if (actionSetAndMonster == null) return;
        Location? location = GetLocationForHero(hero, settlement);

        if (location == null)
        {
            if (WipLog.IsDebugEnabled) WipLog.Debug($"No location found for {hero.Name} in {settlement.Name}.");
            return;
        }

        AgentData agentData = CreateAgentData(hero, party, actionSetAndMonster.Item2);
        LocationCharacter locationCharacter = CreateLocationCharacter(agentData, actionSetAndMonster.Item1, settlement);

        location.AddCharacter(locationCharacter);

        if (WipLog.IsDebugEnabled) WipLog.Debug($"Added Lord {hero.Name} to {settlement.Name} location {location.Name}.");
    }

    private static Location? GetLocationForHero(Hero hero, Settlement settlement)
    {
        if (settlement.IsFortification)
        {
            if (hero.IsWanderer && !settlement.IsCastle)
                return LocationComplex.Current.GetLocationWithId(VanillaIds.TavernLocation);
            return LocationComplex.Current.GetLocationWithId(VanillaIds.LordsHallLocation);
        }

        if (settlement.IsVillage)
            return LocationComplex.Current.GetLocationWithId(VanillaIds.VillageCenterLocation);

        return LocationComplex.Current.GetLocationWithId(VanillaIds.CenterLocation);
    }

    private static AgentData CreateAgentData(Hero hero, MobileParty party, Monster monster)
    {
        IFaction? mapFaction = hero.MapFaction;
        uint color1 = mapFaction?.Color ?? Balance.SettlementLocation.DefaultClothingColor;
        uint color2 = color1;

        PartyAgentOrigin origin = new(
            party.Party,
            hero.CharacterObject,
            -1,
            default(UniqueTroopDescriptor),
            false
        );

        return new AgentData(origin)
            .Monster(monster)
            .NoHorses(true)
            .ClothingColor1(color1)
            .ClothingColor2(color2);
    }

    private static LocationCharacter CreateLocationCharacter(AgentData agentData, string actionSet, Settlement settlement) =>
        new(
            agentData,
            new LocationCharacter.AddBehaviorsDelegate(
                SandBoxManager.Instance.AgentBehaviorManager.AddFixedCharacterBehaviors
            ),
            VanillaIds.NotableSpawnTag,
            true,
            LocationCharacter.CharacterRelations.Neutral,
            actionSet,
            !settlement.IsVillage,
            false,
            null,
            false,
            false,
            true
        );

    private static Tuple<string, Monster> GetActionSetAndMonster(CharacterObject character)
    {
        Monster monsterSuffix = FaceGen.GetMonsterWithSuffix(character.Race, VanillaIds.SettlementMonsterSuffix);
        string actionSet = ActionSetCode.GenerateActionSetNameWithSuffix(
            monsterSuffix,
            character.IsFemale,
            VanillaIds.LordActionSetSuffix
        );

        return new Tuple<string, Monster>(actionSet, monsterSuffix);
    }
}
