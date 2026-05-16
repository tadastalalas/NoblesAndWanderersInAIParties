using System;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WanderersInParties.Services
{
    public class SettlementLocationService
    {
        private readonly MCMSettings _settings;

        public SettlementLocationService(MCMSettings settings)
        {
            _settings = settings;
        }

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
                || mobileParty.LeaderHero == null 
                || LocationComplex.Current == null)
            {
                return;
            }

            var leaderHero = mobileParty.LeaderHero;
            var roster = mobileParty.MemberRoster.GetTroopRoster().ToList();

            foreach (var troopElement in roster)
            {
                if (!troopElement.Character.IsHero)
                    continue;

                var hero = troopElement.Character.HeroObject;

                if (!ShouldRemoveHeroFromLocation(hero, leaderHero, mobileParty))
                    continue;

                var location = LocationComplex.Current.GetLocationOfCharacter(hero);
                location?.RemoveCharacter(hero);
            }
        }

        private bool ShouldRemoveHeroFromLocation(Hero hero, Hero leaderHero, MobileParty party)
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

        private void AddOtherPartiesHeroesFromSettlement(Settlement settlement)
        {
            if (_settings.Debug) InformationManager.DisplayMessage(new InformationMessage("AddOtherPartiesHeroes fired"));

            if (settlement == null) return;

            foreach (var party in settlement.Parties)
            {
                if (party == MobileParty.MainParty) continue;
                if (party.IsGarrison || party.IsMilitia || party.IsVillager || party.IsCaravan || party.IsBandit) continue;
                if (party.MapFaction != null && settlement.MapFaction != null && party.MapFaction.IsAtWarWith(settlement.MapFaction)) continue;
                AddPartyHeroesToLocation(party, settlement);
            }
        }

        private void AddOtherPartiesHeroesToSettlement(MobileParty party, Settlement settlement)
        {
            if (party?.LeaderHero == null || party.LeaderHero == Hero.MainHero || settlement == null) return;
            AddPartyHeroesToLocation(party, settlement);
        }

        private void AddPartyHeroesToLocation(MobileParty party, Settlement settlement)
        {
            var leaderHero = party.LeaderHero;
            var roster = party.MemberRoster.GetTroopRoster().ToList();

            foreach (var troopElement in roster)
            {
                if (!troopElement.Character.IsHero)
                    continue;

                var hero = troopElement.Character.HeroObject;

                if (!ShouldAddHeroToLocation(hero, leaderHero, party))
                    continue;

                TryAddHeroToSettlementLocation(hero, party, settlement);
            }
        }

        private bool ShouldAddHeroToLocation(Hero hero, Hero leaderHero, MobileParty party)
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

        private void TryAddHeroToSettlementLocation(Hero hero, MobileParty party, Settlement settlement)
        {
            var actionSetAndMonster = GetActionSetAndMonster(hero.CharacterObject);

            if (actionSetAndMonster == null)
                return;

            var location = GetLocationForHero(hero, settlement);

            if (location == null)
            {
                if (_settings.Debug)
                {
                    InformationManager.DisplayMessage(
                        new InformationMessage($"No location found for {hero.Name} in {settlement.Name}")
                    );
                }
                return;
            }

            var agentData = CreateAgentData(hero, party, actionSetAndMonster.Item2);
            var locationCharacter = CreateLocationCharacter(agentData, actionSetAndMonster.Item1, settlement);

            location.AddCharacter(locationCharacter);

            if (_settings.Debug)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage($"Added {hero.Name} to {settlement.Name}")
                );
            }
        }

        private Location GetLocationForHero(Hero hero, Settlement settlement)
        {
            if (settlement.IsFortification)
            {
                if (hero.IsWanderer && !settlement.IsCastle)
                {
                    return LocationComplex.Current.GetLocationWithId("tavern");
                }
                return LocationComplex.Current.GetLocationWithId("lordshall");
            }

            if (settlement.IsVillage)
            {
                return LocationComplex.Current.GetLocationWithId("village_center");
            }

            return LocationComplex.Current.GetLocationWithId("center");
        }

        private AgentData CreateAgentData(Hero hero, MobileParty party, Monster monster)
        {
            IFaction mapFaction = hero.MapFaction;
            uint color1 = mapFaction?.Color ?? 4291609515U;
            uint color2 = color1;

            var origin = new PartyAgentOrigin(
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

        private LocationCharacter CreateLocationCharacter(AgentData agentData, string actionSet, Settlement settlement)
        {
            return new LocationCharacter(
                agentData,
                new LocationCharacter.AddBehaviorsDelegate(
                    SandBoxManager.Instance.AgentBehaviorManager.AddFixedCharacterBehaviors
                ),
                "sp_notable",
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
        }

        private static Tuple<string, Monster> GetActionSetAndMonster(CharacterObject character)
        {
            var monsterSuffix = FaceGen.GetMonsterWithSuffix(character.Race, "_settlement");
            var actionSet = ActionSetCode.GenerateActionSetNameWithSuffix(
                monsterSuffix,
                character.IsFemale,
                "_lord"
            );

            return new Tuple<string, Monster>(actionSet, monsterSuffix);
        }
    }
}