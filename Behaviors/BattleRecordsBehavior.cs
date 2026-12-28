using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: Battle records: enemies defeated per hero and troop type, battles fought and won and the largest victory per hero (encyclopedia, promotion merit) | gate: always (counting starts at install)
public sealed class BattleRecordsBehavior : CampaignBehaviorBase
{
    // Character id -> enemies defeated (killed or knocked out), split by victim.
    private Dictionary<string, int> _defeatedTroops = [];
    private Dictionary<string, int> _defeatedBandits = [];
    private Dictionary<string, int> _defeatedMercenaries = [];
    private Dictionary<string, int> _defeatedHeroes = [];

    // Hero id -> counted battles fought / won (only battles with a winner).
    private Dictionary<string, int> _battlesFought = [];
    private Dictionary<string, int> _battlesWon = [];

    // Hero id -> largest won battle: troops of both sides at the start, campaign year, nearest settlement id.
    private Dictionary<string, int> _largestVictorySize = [];
    private Dictionary<string, int> _largestVictoryYear = [];
    private Dictionary<string, string> _largestVictoryPlace = [];

    internal static BattleRecordsBehavior? Instance { get; private set; }

    public BattleRecordsBehavior()
    {
        Instance = this;
    }

    public override void RegisterEvents()
    {
        CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnMapEventEnded);
    }

    // Keys: wip_battlerecords_defeatedtroops, _defeatedbandits, _defeatedmercenaries, _defeatedheroes, _fought, _won, _largestsize, _largestyear, _largestplace
    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("wip_battlerecords_defeatedtroops", ref _defeatedTroops);
        dataStore.SyncData("wip_battlerecords_defeatedbandits", ref _defeatedBandits);
        dataStore.SyncData("wip_battlerecords_defeatedmercenaries", ref _defeatedMercenaries);
        dataStore.SyncData("wip_battlerecords_defeatedheroes", ref _defeatedHeroes);
        dataStore.SyncData("wip_battlerecords_fought", ref _battlesFought);
        dataStore.SyncData("wip_battlerecords_won", ref _battlesWon);
        dataStore.SyncData("wip_battlerecords_largestsize", ref _largestVictorySize);
        dataStore.SyncData("wip_battlerecords_largestyear", ref _largestVictoryYear);
        dataStore.SyncData("wip_battlerecords_largestplace", ref _largestVictoryPlace);
        _defeatedTroops ??= [];
        _defeatedBandits ??= [];
        _defeatedMercenaries ??= [];
        _defeatedHeroes ??= [];
        _battlesFought ??= [];
        _battlesWon ??= [];
        _largestVictorySize ??= [];
        _largestVictoryYear ??= [];
        _largestVictoryPlace ??= [];
    }

    #region Defeated (hot path: every finishing strike and every agent removal)
    // Strikers: every troop type and every hero except notables and children.
    internal void RecordDefeat(CharacterObject? striker, CharacterObject? victim)
    {
        if (striker == null || victim == null || (striker.IsHero && striker == victim)) return;
        if (striker.IsHero)
        {
            Hero hero = striker.HeroObject;
            if (hero == null || hero.IsNotable || hero.IsChild) return;
        }

        Dictionary<string, int> bucket = victim.IsHero ? _defeatedHeroes
            : victim.Occupation == Occupation.Bandit ? _defeatedBandits
            : victim.Occupation == Occupation.Mercenary ? _defeatedMercenaries
            : _defeatedTroops;
        string id = striker.StringId;
        bucket.TryGetValue(id, out int count);
        bucket[id] = count + 1;
    }

    internal int GetDefeatedTroops(CharacterObject character) => Get(_defeatedTroops, character.StringId);

    internal int GetDefeatedBandits(CharacterObject character) => Get(_defeatedBandits, character.StringId);

    internal int GetDefeatedMercenaries(CharacterObject character) => Get(_defeatedMercenaries, character.StringId);

    internal int GetDefeatedHeroes(CharacterObject character) => Get(_defeatedHeroes, character.StringId);

    internal int GetDefeatedTotal(CharacterObject character)
    {
        string id = character.StringId;
        return Get(_defeatedTroops, id) + Get(_defeatedBandits, id) + Get(_defeatedMercenaries, id) + Get(_defeatedHeroes, id);
    }
    #endregion

    #region Battles
    internal int GetBattlesFought(Hero hero) => Get(_battlesFought, hero.StringId);

    internal int GetBattlesWon(Hero hero) => Get(_battlesWon, hero.StringId);

    internal bool TryGetLargestVictory(Hero hero, out int size, out int year, out Settlement? place)
    {
        place = null;
        year = 0;
        if (!_largestVictorySize.TryGetValue(hero.StringId, out size)) return false;
        _largestVictoryYear.TryGetValue(hero.StringId, out year);
        if (_largestVictoryPlace.TryGetValue(hero.StringId, out string placeId)) place = Settlement.Find(placeId);
        return true;
    }

    private void OnMapEventEnded(MapEvent mapEvent)
    {
        if (mapEvent == null || !IsCountedBattle(mapEvent)) return;

        // No winner: besiegers who retreat from an assault keep the siege and attack again (vanilla then ends the battle
        // undecided, 1.4.8 and 1.5.7), or peace ended it. Not a battle won or lost, so it doesn't count for either side.
        BattleSideEnum winner = mapEvent.WinningSide;
        if (winner == BattleSideEnum.None) return;

        MapEventSide attacker = mapEvent.AttackerSide;
        MapEventSide defender = mapEvent.DefenderSide;
        int attackerTroops = attacker.HealthyTroopCountAtMapEventStart;
        int defenderTroops = defender.HealthyTroopCountAtMapEventStart;
        int size = attackerTroops + defenderTroops;
        Settlement? place = mapEvent.MapEventSettlement;
        if (place == null)
        {
            CampaignVec2 position = mapEvent.Position;
            place = SettlementHelper.FindNearestSettlementToPoint(position);
        }

        RecordSide(attacker, defenderTroops, winner == BattleSideEnum.Attacker, size, place);
        RecordSide(defender, attackerTroops, winner == BattleSideEnum.Defender, size, place);
    }

    // Field battles (land or sea), sieges, sally-outs, battles outside a siege and naval blockades. Raids, forced
    // volunteers/supplies and hideouts are not battles.
    private static bool IsCountedBattle(MapEvent mapEvent)
    {
        switch (mapEvent.EventType)
        {
            case MapEvent.BattleTypes.FieldBattle:
            case MapEvent.BattleTypes.Siege:
            case MapEvent.BattleTypes.SallyOut:
            case MapEvent.BattleTypes.SiegeOutside:
            case MapEvent.BattleTypes.BlockadeBattle:
            case MapEvent.BattleTypes.BlockadeSallyOutBattle:
#if !LOWER_THAN_1_5
            // 1.5.7 only: the type does not exist in 1.4.8.
            case MapEvent.BattleTypes.SiegeAmbush:
#endif
                return true;
            default:
                return false;
        }
    }

    private void RecordSide(MapEventSide side, int enemyTroops, bool won, int size, Settlement? place)
    {
        if (enemyTroops < Balance.BattleRecords.MinEnemyTroops) return;

        int year = CampaignTime.Now.GetYear;
        MBReadOnlyList<MapEventParty> parties = side.Parties;
        for (int i = 0; i < parties.Count; i++)
        {
            foreach (FlattenedTroopRosterElement element in parties[i].Troops)
            {
                Hero? hero = element.Troop?.HeroObject;
                if (hero == null || hero.IsNotable || hero.IsChild) continue;

                string id = hero.StringId;
                _battlesFought[id] = Get(_battlesFought, id) + 1;
                if (!won) continue;

                _battlesWon[id] = Get(_battlesWon, id) + 1;
                if (size <= Get(_largestVictorySize, id)) continue;

                _largestVictorySize[id] = size;
                _largestVictoryYear[id] = year;
                if (place != null) _largestVictoryPlace[id] = place.StringId;
                else _largestVictoryPlace.Remove(id);
            }
        }
    }
    #endregion

    private static int Get(Dictionary<string, int> map, string id) => map.TryGetValue(id, out int value) ? value : 0;
}
