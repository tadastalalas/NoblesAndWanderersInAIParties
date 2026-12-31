using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.ClanManagement;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// WIP-FEATURE: Clan screen "Follow me" toggle for clan members in the main party | gate: always (shown only for eligible heroes)
// WIP-FEATURE: Married companions are marked in the clan screen | gate: always (no couple, no mark)
[ViewModelMixin]
public sealed class ClanLordItemVMMixin : BaseViewModelMixin<ClanLordItemVM>
{
    private readonly Hero? _hero;
    private bool _wipCanFollow;
    private bool _wipIsFollowing;
    private string _wipFollowText = "";
    private HintViewModel _followHint = new();
    private bool _wipIsMarried;
    private HintViewModel _marriedHint = new();

    public ClanLordItemVMMixin(ClanLordItemVM vm) : base(vm)
    {
        _hero = vm.GetHero();
        Refresh();
    }

    [DataSourceProperty]
    public bool WipCanFollow { get => _wipCanFollow; set => SetField(ref _wipCanFollow, value, nameof(WipCanFollow)); }

    [DataSourceProperty]
    public bool WipIsFollowing { get => _wipIsFollowing; set => SetField(ref _wipIsFollowing, value, nameof(WipIsFollowing)); }

    [DataSourceProperty]
    public string WipFollowText { get => _wipFollowText; set => SetField(ref _wipFollowText, value, nameof(WipFollowText)); }

    [DataSourceProperty]
    public bool WipIsMarried { get => _wipIsMarried; set => SetField(ref _wipIsMarried, value, nameof(WipIsMarried)); }

    public override void OnRefresh() => Refresh();

    [DataSourceMethod]
    public void ExecuteWipToggleFollow()
    {
        FollowPlayerBehavior? behavior = FollowPlayerBehavior.Instance;
        if (_hero == null || behavior == null || !FollowPlayerBehavior.CanFollow(_hero)) return;
        behavior.SetFollowing(_hero, !WipIsFollowing);
        WipIsFollowing = behavior.IsFollowing(_hero);
    }
    
    [DataSourceMethod]
    public void ExecuteWipBeginHint() => _followHint.ExecuteBeginHint();

    [DataSourceMethod]
    public void ExecuteWipEndHint() => _followHint.ExecuteEndHint();

    [DataSourceMethod]
    public void ExecuteWipBeginMarriedHint() => _marriedHint.ExecuteBeginHint();

    [DataSourceMethod]
    public void ExecuteWipEndMarriedHint() => _marriedHint.ExecuteEndHint();

    private void Refresh()
    {
        FollowPlayerBehavior? behavior = FollowPlayerBehavior.Instance;
        WipCanFollow = _hero != null && behavior != null && FollowPlayerBehavior.CanFollow(_hero);
        WipIsFollowing = _hero != null && behavior?.IsFollowing(_hero) == true;
        WipFollowText = Texts.FollowMe.ToString();
        _followHint = new HintViewModel(Texts.FollowMeHint);
        TextObject? married = CoupleMarks.GetText(_hero);
        WipIsMarried = married != null;
        _marriedHint = new HintViewModel(married);
    }
}