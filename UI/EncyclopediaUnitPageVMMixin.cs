using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.Encyclopedia.Pages;
using TaleWorlds.Library;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// WIP-FEATURE: "Defeated" line on the encyclopedia troop page | gate: the troop type has defeated at least one enemy
// No refresh hook: EncyclopediaUnitPageVM.RefreshValues reads CampaignUIHelper.SkillObjectComparerInstance, and patching it at module
// load runs CampaignUIHelper's static constructor before game texts exist (GameTexts.FindText), which breaks character creation.
// The values are filled once when the page opens; they cannot change while it is open.
[ViewModelMixin]
public sealed class EncyclopediaUnitPageVMMixin : BaseViewModelMixin<EncyclopediaUnitPageVM>
{
    private readonly CharacterObject? _character;
    private bool _wipHasDefeated;
    private string _wipDefeatedLabel = "";
    private string _wipDefeatedValue = "";

    public EncyclopediaUnitPageVMMixin(EncyclopediaUnitPageVM vm) : base(vm)
    {
        _character = vm.Obj as CharacterObject;
        Refresh();
    }

    [DataSourceProperty]
    public bool WipHasDefeated { get => _wipHasDefeated; set => SetField(ref _wipHasDefeated, value, nameof(WipHasDefeated)); }

    [DataSourceProperty]
    public string WipDefeatedLabel { get => _wipDefeatedLabel; set => SetField(ref _wipDefeatedLabel, value, nameof(WipDefeatedLabel)); }

    [DataSourceProperty]
    public string WipDefeatedValue { get => _wipDefeatedValue; set => SetField(ref _wipDefeatedValue, value, nameof(WipDefeatedValue)); }

    private void Refresh()
    {
        BattleRecordsBehavior? records = BattleRecordsBehavior.Instance;
        CharacterObject? character = _character;
        if (records == null || character == null || Campaign.Current == null)
        {
            WipHasDefeated = false;
            return;
        }

        int troops = records.GetDefeatedTroops(character);
        int bandits = records.GetDefeatedBandits(character);
        int mercenaries = records.GetDefeatedMercenaries(character);
        int heroes = records.GetDefeatedHeroes(character);
        int total = troops + bandits + mercenaries + heroes;

        WipHasDefeated = total > 0;
        WipDefeatedLabel = Texts.DefeatedLabel.ToString();
        WipDefeatedValue = Texts.DefeatedValue(total, troops, bandits, mercenaries, heroes).ToString();
    }
}
