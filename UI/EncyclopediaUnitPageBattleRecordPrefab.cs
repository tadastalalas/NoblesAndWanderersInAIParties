using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace WanderersInParties.UI;

// WIP-FEATURE: "Defeated" line on the encyclopedia troop page | gate: always (hidden without a record) | last child of the left column, above the equipment set selector; checked against the 1.5.7 SandBox EncyclopediaUnitPage.xml (one BookmarkButton)
[PrefabExtension("EncyclopediaUnitPage", "descendant::ButtonWidget[@Id='BookmarkButton']")]
public sealed class EncyclopediaUnitPageBattleRecordPrefab : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Append;

    [PrefabExtensionText]
    public string Text => """
        <ListPanel DoNotAcceptEvents="true" WidthSizePolicy="StretchToParent" HeightSizePolicy="CoverChildren" StackLayout.LayoutMethod="VerticalTopToBottom" VerticalAlignment="Bottom" MarginLeft="20" MarginRight="20" MarginBottom="110" IsVisible="@WipHasDefeated">
          <Children>
            <RichTextWidget WidthSizePolicy="StretchToParent" HeightSizePolicy="CoverChildren" Brush="Encyclopedia.Stat.DefinitionText" Brush.TextHorizontalAlignment="Center" Text="@WipDefeatedLabel" />
            <RichTextWidget WidthSizePolicy="StretchToParent" HeightSizePolicy="CoverChildren" Brush="Encyclopedia.Stat.ValueText" Brush.TextHorizontalAlignment="Center" Text="@WipDefeatedValue" />
          </Children>
        </ListPanel>
        """;
}
