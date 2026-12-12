using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Library;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// WIP-FEATURE: Battle record panel on the encyclopedia hero page (Battle Records heading; defeated, battles won, largest victory) | gate: the hero has a record and the player knows his details
// Hooks RefreshValues, never Refresh: RefreshValues only calls methods, while Refresh reads CampaignUIHelper's static fields, and patching
// it at module load would run CampaignUIHelper's static constructor before game texts exist (breaks character creation; same note in Bellum Civile).
[ViewModelMixin(nameof(EncyclopediaHeroPageVM.RefreshValues))]
public sealed class EncyclopediaHeroPageVMMixin : BaseViewModelMixin<EncyclopediaHeroPageVM>
{
    private readonly Hero? _hero;
    private bool _wipHasBattleRecord;
    private bool _wipHasBattles;
    private bool _wipHasLargestVictory;
    private string _wipDefeatedLabel = "";
    private string _wipDefeatedValue = "";
    private string _wipBattlesLabel = "";
    private string _wipBattlesValue = "";
    private string _wipLargestVictoryLabel = "";
    private string _wipLargestVictoryValue = "";
    private string _wipBattleRecordsText = "";

    public EncyclopediaHeroPageVMMixin(EncyclopediaHeroPageVM vm) : base(vm)
    {
        _hero = vm.Obj as Hero;
        Refresh();
    }

    [DataSourceProperty]
    public bool WipHasBattleRecord { get => _wipHasBattleRecord; set => SetField(ref _wipHasBattleRecord, value, nameof(WipHasBattleRecord)); }

    [DataSourceProperty]
    public bool WipHasBattles { get => _wipHasBattles; set => SetField(ref _wipHasBattles, value, nameof(WipHasBattles)); }

    [DataSourceProperty]
    public bool WipHasLargestVictory { get => _wipHasLargestVictory; set => SetField(ref _wipHasLargestVictory, value, nameof(WipHasLargestVictory)); }

    [DataSourceProperty]
    public string WipDefeatedLabel { get => _wipDefeatedLabel; set => SetField(ref _wipDefeatedLabel, value, nameof(WipDefeatedLabel)); }

    [DataSourceProperty]
    public string WipDefeatedValue { get => _wipDefeatedValue; set => SetField(ref _wipDefeatedValue, value, nameof(WipDefeatedValue)); }

    [DataSourceProperty]
    public string WipBattlesLabel { get => _wipBattlesLabel; set => SetField(ref _wipBattlesLabel, value, nameof(WipBattlesLabel)); }

    [DataSourceProperty]
    public string WipBattlesValue { get => _wipBattlesValue; set => SetField(ref _wipBattlesValue, value, nameof(WipBattlesValue)); }

    [DataSourceProperty]
    public string WipLargestVictoryLabel { get => _wipLargestVictoryLabel; set => SetField(ref _wipLargestVictoryLabel, value, nameof(WipLargestVictoryLabel)); }

    [DataSourceProperty]
    public string WipLargestVictoryValue { get => _wipLargestVictoryValue; set => SetField(ref _wipLargestVictoryValue, value, nameof(WipLargestVictoryValue)); }

    [DataSourceProperty]
    public string WipBattleRecordsText { get => _wipBattleRecordsText; set => SetField(ref _wipBattleRecordsText, value, nameof(WipBattleRecordsText)); }

    public override void OnRefresh() => Refresh();

    private void Refresh()
    {
        WipBattleRecordsText = Texts.BattleRecordsTitle.ToString();
        BattleRecordsBehavior? records = BattleRecordsBehavior.Instance;
        Hero? hero = _hero;
        CharacterObject? character = hero?.CharacterObject;
        if (records == null || hero == null || character == null || Campaign.Current == null
            || !Campaign.Current.Models.InformationRestrictionModel.DoesPlayerKnowDetailsOf(hero))
        {
            WipHasBattleRecord = false;
            return;
        }

        int troops = records.GetDefeatedTroops(character);
        int bandits = records.GetDefeatedBandits(character);
        int mercenaries = records.GetDefeatedMercenaries(character);
        int heroes = records.GetDefeatedHeroes(character);
        int total = troops + bandits + mercenaries + heroes;
        int fought = records.GetBattlesFought(hero);
        int won = records.GetBattlesWon(hero);
        bool hasLargest = records.TryGetLargestVictory(hero, out int size, out int year, out Settlement? place);

        WipHasBattleRecord = total > 0 || fought > 0;
        WipHasBattles = fought > 0;
        WipHasLargestVictory = hasLargest;
        WipDefeatedLabel = Texts.DefeatedLabel.ToString();
        WipDefeatedValue = Texts.DefeatedValue(total, troops, bandits, mercenaries, heroes).ToString();
        WipBattlesLabel = Texts.BattlesLabel.ToString();
        WipBattlesValue = Texts.BattlesValue(won, fought).ToString();
        WipLargestVictoryLabel = Texts.LargestVictoryLabel.ToString();
        WipLargestVictoryValue = hasLargest ? Texts.LargestVictoryValue(place?.Name ?? Texts.UnknownLocation, year, size).ToString() : "";
    }
}
