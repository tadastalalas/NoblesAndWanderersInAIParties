using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Library;

namespace WanderersInParties.UI;

// WIP-FEATURE: Employer clan banners on employed wanderer portraits | gate: always
// WIP-FEATURE: Married wanderers are marked in the town menu | gate: always (no couple, no mark)
// The town menu refreshes every portrait when somebody comes or goes: a mark never outlives a marriage or a job.
[ViewModelMixin(nameof(GameMenuPartyItemVM.RefreshProperties))]
public sealed class GameMenuPartyItemVMMixin : BaseViewModelMixin<GameMenuPartyItemVM>
{
    private readonly Hero? _hero;
    private Clan? _employer;
    private bool _wipHasEmployerBanner;
    private BannerImageIdentifierVM _wipEmployerBanner = new(null);
    private bool _wipIsMarried;

    public GameMenuPartyItemVMMixin(GameMenuPartyItemVM vm) : base(vm)
    {
        _hero = vm.Party == null ? vm.Character?.HeroObject : null;
        Refresh();
    }

    [DataSourceProperty]
    public bool WipHasEmployerBanner { get => _wipHasEmployerBanner; set => SetField(ref _wipHasEmployerBanner, value, nameof(WipHasEmployerBanner)); }

    [DataSourceProperty]
    public BannerImageIdentifierVM WipEmployerBanner { get => _wipEmployerBanner; set => SetField(ref _wipEmployerBanner, value, nameof(WipEmployerBanner)); }

    [DataSourceProperty]
    public bool WipIsMarried { get => _wipIsMarried; set => SetField(ref _wipIsMarried, value, nameof(WipIsMarried)); }

    public override void OnRefresh() => Refresh();

    private void Refresh()
    {
        WipIsMarried = CoupleMarks.GetText(_hero) != null;

        Clan? employer = _hero?.IsWanderer == true ? _hero.CompanionOf : null;
        if (employer == _employer) return;
        _employer = employer;
        WipEmployerBanner = new BannerImageIdentifierVM(employer?.Banner, employer?.Banner != null);
        WipHasEmployerBanner = employer?.Banner != null;
    }
}
