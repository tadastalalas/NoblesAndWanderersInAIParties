using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace WanderersInParties.UI;

// WIP-FEATURE: Employer clan banners on employed wanderer portraits | gate: always
[PrefabExtension("GameMenuPartyItem", "descendant::Widget[@Id='RelationBackgroundWidget']/Children/ImageIdentifierWidget[@Id='CharacterImage']")]
public sealed class GameMenuPartyItemBannerPrefab : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Append;

    [PrefabExtensionText]
    public string Text => """
                          <Widget WidthSizePolicy="Fixed" HeightSizePolicy="Fixed" SuggestedWidth="23.4" SuggestedHeight="29.77" HorizontalAlignment="Left" VerticalAlignment="Top" MarginLeft="3" MarginTop="3" IsVisible="@WipHasEmployerBanner" DoNotAcceptEvents="true">
                            <Children>
                              <MaskedTextureWidget DataSource="{WipEmployerBanner}" WidthSizePolicy="StretchToParent" HeightSizePolicy="StretchToParent" Brush="Flat.Tuple.Banner.Small.Hero" AdditionalArgs="@AdditionalArgs" ImageId="@Id" TextureProviderName="@TextureProviderName" IsDisabled="true" DoNotAcceptEvents="true" />
                            </Children>
                          </Widget>
                          """;
}