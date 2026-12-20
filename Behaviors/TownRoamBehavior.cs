using System;
using System.Collections.Generic;
using SandBox;
using SandBox.CampaignBehaviors;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Hireable wanderers and some visiting nobles walk the town center by day; back to tavern / keep at night, bad weather, siege, and for an hour after a menu visit | gate: setting:WanderersRoamTownCenter, setting:NoblesRoamTownCenter
public sealed class TownRoamBehavior : CampaignBehaviorBase
{
    // Hero → our street character, the original character to restore, where it came from.
    private readonly Dictionary<Hero, (LocationCharacter Roaming, LocationCharacter Original, Location Home, bool IsNoble)> _roaming = [];
    private readonly Dictionary<Hero, bool> _nobleRolls = [];
    // Heroes visited from the town menu stay at their tavern / hall until this time (or until the player leaves town).
    private readonly Dictionary<Hero, CampaignTime> _visitHolds = [];
    private readonly List<Hero> _candidates = [];
    private int _rollDay = -1;

    public override void RegisterEvents()
    {
        CampaignEvents.BeforeMissionOpenedEvent.AddNonSerializedListener(this, OnBeforeMissionOpened);
        CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, OnSettlementLeft);
        CampaignEvents.PlayerStartTalkFromMenu.AddNonSerializedListener(this, OnPlayerStartTalkFromMenu);
    }

    public override void SyncData(IDataStore dataStore) { }

    // The menu "visit" opens the scene where the hero is now; keep him there so the conversation can start.
    private void OnPlayerStartTalkFromMenu(Hero hero)
    {
        Location? location = hero == null ? null : LocationComplex.Current?.GetLocationOfCharacter(hero);
        if (location == null || location.StringId == VanillaIds.CenterLocation) return;
        _visitHolds[hero!] = CampaignTime.HoursFromNow(Balance.SettlementLocation.VisitHoldHours);
    }

    private bool IsHeldByVisit(Hero hero)
    {
        if (!_visitHolds.TryGetValue(hero, out CampaignTime until)) return false;
        if (until.IsFuture) return true;
        _visitHolds.Remove(hero);
        return false;
    }

    private void OnBeforeMissionOpened()
    {
        Settlement? settlement = Settlement.CurrentSettlement;
        LocationComplex? complex = LocationComplex.Current;
        if (settlement == null || complex == null || !settlement.IsTown || complex != settlement.LocationComplex) return;
        Location? center = complex.GetLocationWithId(VanillaIds.CenterLocation);
        Location? tavern = complex.GetLocationWithId(VanillaIds.TavernLocation);
        Location? hall = complex.GetLocationWithId(VanillaIds.LordsHallLocation);
        if (center == null || tavern == null || hall == null) return;

        bool streetsOpen = AreStreetsOpen(settlement);
        CollectCandidates(tavern, hall);
        for (int i = 0; i < _candidates.Count; i++)
        {
            Hero hero = _candidates[i];
            bool canRoam = streetsOpen && !IsHeldByVisit(hero);
            if (IsHireableWanderer(hero))
                Place(hero, complex, center, tavern, canRoam && ModSettings.WanderersRoamTownCenter, false);
            else if (IsRoamingNobleCandidate(hero, settlement))
                Place(hero, complex, center, hall, canRoam && ModSettings.NoblesRoamTownCenter && RollNoble(hero), true);
        }
    }

    private void CollectCandidates(Location tavern, Location hall)
    {
        _candidates.Clear();
        foreach (Hero hero in _roaming.Keys) _candidates.Add(hero);
        AddHeroes(tavern);
        AddHeroes(hall);
    }

    private void AddHeroes(Location location)
    {
        foreach (LocationCharacter character in location.GetCharacterList())
        {
            Hero? hero = character?.Character?.HeroObject;
            if (hero != null && !_candidates.Contains(hero)) _candidates.Add(hero);
        }
    }

    private void Place(Hero hero, LocationComplex complex, Location center, Location home, bool roam, bool isNoble)
    {
        Location? current = complex.GetLocationOfCharacter(hero);
        LocationCharacter? character = complex.GetLocationCharacterOfHero(hero);
        if (current == null || character == null) return;
        bool isOurs = _roaming.TryGetValue(hero, out (LocationCharacter Roaming, LocationCharacter Original, Location Home, bool IsNoble) entry)
            && entry.Roaming == character;

        if (roam)
        {
            if (isOurs)
            {
                // Vanilla moves heroes back to their model location after every mission; put ours back on the street.
                if (current != center) complex.ChangeLocation(character, current, center);
                return;
            }
            if (current != home) return;
            LocationCharacter street = isNoble ? CreateRoamingNoble(hero) : CreateRoamingWanderer(hero);
            home.RemoveCharacter(hero);
            center.AddCharacter(street);
            _roaming[hero] = (street, character, home, isNoble);
            return;
        }

        if (!isOurs) return;
        current.RemoveCharacter(hero);
        entry.Home.AddCharacter(entry.Original);
        _roaming.Remove(hero);
    }

    private void OnSettlementLeft(MobileParty party, Settlement settlement)
    {
        if (party != MobileParty.MainParty) return;
        LocationComplex? complex = settlement?.LocationComplex;
        if (complex != null)
        {
            foreach (KeyValuePair<Hero, (LocationCharacter Roaming, LocationCharacter Original, Location Home, bool IsNoble)> pair in _roaming)
            {
                Hero hero = pair.Key;
                if (complex.GetLocationCharacterOfHero(hero) != pair.Value.Roaming) continue;
                complex.GetLocationOfCharacter(hero)?.RemoveCharacter(hero);
                if (hero.IsAlive && !hero.IsPrisoner && hero.CurrentSettlement == settlement) pair.Value.Home.AddCharacter(pair.Value.Original);
            }
        }
        _roaming.Clear();
        _nobleRolls.Clear();
        _visitHolds.Clear();
        _rollDay = -1;
    }

    private bool RollNoble(Hero hero)
    {
        int today = (int)CampaignTime.Now.ToDays;
        if (today != _rollDay)
        {
            _rollDay = today;
            _nobleRolls.Clear();
        }
        if (_nobleRolls.TryGetValue(hero, out bool roams)) return roams;
        roams = MBRandom.RandomFloat < ModSettings.NobleRoamChance && CountRoamingNobles() < ModSettings.MaxRoamingNobles;
        _nobleRolls[hero] = roams;
        return roams;
    }

    private int CountRoamingNobles()
    {
        int count = 0;
        foreach ((LocationCharacter Roaming, LocationCharacter Original, Location Home, bool IsNoble) value in _roaming.Values)
            if (value.IsNoble) count++;
        return count;
    }

    private static bool AreStreetsOpen(Settlement settlement)
    {
        if (settlement.IsUnderSiege || !CampaignTime.Now.IsDayTime) return false;
        MapWeatherModel.WeatherEvent weather = Campaign.Current.Models.MapWeatherModel.GetWeatherEventInPosition(settlement.Position.ToVec2());
        return weather != MapWeatherModel.WeatherEvent.HeavyRain && weather != MapWeatherModel.WeatherEvent.Blizzard;
    }

    private static bool IsHireableWanderer(Hero hero) =>
        hero != null && hero.IsWanderer && hero.IsAlive && !hero.IsPrisoner
        && hero.Clan == null && hero.CompanionOf == null && hero.PartyBelongedTo == null;

    private static bool IsRoamingNobleCandidate(Hero hero, Settlement settlement)
    {
        if (hero == null || hero == Hero.MainHero || !hero.IsLord || !hero.IsAlive || hero.IsPrisoner) return false;
        if (hero.Clan == Clan.PlayerClan || hero.PartyBelongedTo == MobileParty.MainParty || hero.CurrentSettlement != settlement) return false;
        if (hero.Age < Campaign.Current.Models.AgeModel.HeroComesOfAge) return false;
        // The governor, the town owner and the ruler (with spouses) stay at their posts.
        if (hero.GovernorOf == settlement.Town) return false;
        Hero? owner = settlement.OwnerClan?.Leader;
        Hero? ruler = (settlement.MapFaction as Kingdom)?.Leader;
        return hero != owner && hero != owner?.Spouse && hero != ruler && hero != ruler?.Spouse;
    }

    // Mirrors CommonTownsfolkCampaignBehavior.CreateTownsMan/CreateTownsWoman, with the hero as origin.
    private static LocationCharacter CreateRoamingWanderer(Hero hero)
    {
        CharacterObject character = hero.CharacterObject;
        Tuple<string, Monster> actionSet = hero.IsFemale
            ? CommonTownsfolkCampaignBehavior.GetRandomTownsWomanActionSetAndMonster(character.Race)
            : CommonTownsfolkCampaignBehavior.GetRandomTownsManActionSetAndMonster(character.Race);
        AgentData agentData = new AgentData(new PartyAgentOrigin(null, character, -1, default, false, false))
            .Monster(actionSet.Item2)
            .NoHorses(true);
        return new LocationCharacter(agentData, SandBoxManager.Instance.AgentBehaviorManager.AddOutdoorWandererBehaviors,
            VanillaIds.CommonSpawnTag, true, LocationCharacter.CharacterRelations.Neutral, actionSet.Item1,
            true, false, null, false, false, true, null, false);
    }

    // Mirrors HeroAgentSpawnCampaignBehavior's PartyLeader setup (faction colors, "_lord" action set), but walking.
    private static LocationCharacter CreateRoamingNoble(Hero hero)
    {
        CharacterObject character = hero.CharacterObject;
        Monster monster = FaceGen.GetMonsterWithSuffix(character.Race, VanillaIds.SettlementMonsterSuffix);
        uint color = hero.MapFaction?.Color ?? Balance.SettlementLocation.DefaultClothingColor;
        AgentData agentData = new AgentData(new PartyAgentOrigin(hero.PartyBelongedTo?.Party, character, -1, default, false, false))
            .Monster(monster)
            .NoHorses(true)
            .ClothingColor1(color)
            .ClothingColor2(color);
        string actionSet = ActionSetCode.GenerateActionSetNameWithSuffix(monster, hero.IsFemale, VanillaIds.LordActionSetSuffix);
        return new LocationCharacter(agentData, SandBoxManager.Instance.AgentBehaviorManager.AddOutdoorWandererBehaviors,
            VanillaIds.CommonSpawnTag, true, LocationCharacter.CharacterRelations.Neutral, actionSet,
            true, false, null, false, false, true, null, false);
    }
}
