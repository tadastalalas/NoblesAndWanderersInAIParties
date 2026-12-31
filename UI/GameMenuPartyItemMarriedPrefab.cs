using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace WanderersInParties.UI;

// WIP-FEATURE: Married wanderers are marked in the town menu | gate: always (no couple, no mark)
// Top right: vanilla shows the clan banner of nobles there, a wanderer has none. The portrait takes the mouse for itself, so the text is in the hero tooltip.
[PrefabExtension("GameMenuPartyItem", "descendant::Widget[@Id='RelationBackgroundWidget']/Children/ImageIdentifierWidget[@Id='CharacterImage']")]
public sealed class GameMenuPartyItemMarriedPrefab : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Append;

    [PrefabExtensionText]
    public string Text => $"""
                          <BrushWidget WidthSizePolicy="Fixed" HeightSizePolicy="Fixed" SuggestedWidth="28" SuggestedHeight="28" HorizontalAlignment="Right" VerticalAlignment="Top" MarginRight="3" MarginTop="3" {CoupleMarks.RingBrush} IsVisible="@WipIsMarried" DoNotAcceptEvents="true" />
                          """;
}
