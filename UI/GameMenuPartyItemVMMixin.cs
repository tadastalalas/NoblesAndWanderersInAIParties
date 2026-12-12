using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.ViewModels;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Library;

namespace WanderersInParties.UI;

// WIP-FEATURE: Employer clan banners on employed wanderer portraits | gate: always
[ViewModelMixin]
public sealed class GameMenuPartyItemVMMixin : BaseViewModelMixin<GameMenuPartyItemVM>
{
    public GameMenuPartyItemVMMixin(GameMenuPartyItemVM vm) : base(vm)
    {
        var hero = vm.Character?.HeroObject;
        var clan = vm.Party == null && hero?.IsWanderer == true
            ? hero.CompanionOf
            : null;

        WipHasEmployerBanner = clan?.Banner != null;
        WipEmployerBanner = new BannerImageIdentifierVM(
            clan?.Banner, WipHasEmployerBanner);
    }

    [DataSourceProperty]
    public bool WipHasEmployerBanner { get; }

    [DataSourceProperty]
    public BannerImageIdentifierVM WipEmployerBanner { get; }
}