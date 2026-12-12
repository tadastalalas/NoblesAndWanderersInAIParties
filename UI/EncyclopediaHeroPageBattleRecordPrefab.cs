using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace WanderersInParties.UI;

// WIP-FEATURE: Battle record panel on the encyclopedia hero page, under its own "Battle Records" heading | gate: always (hidden without a record) | below the clan stats, KillCounters' anchor; checked against the 1.5.7 SandBox EncyclopediaHeroPage.xml (one InfoContainer)
// Divider + list as siblings (DummyRoot removed), like vanilla's sections, so other mods appending at the same anchor keep their own headings.
[PrefabExtension("EncyclopediaHeroPage", "descendant::Widget[@Id='InfoContainer']")]
public sealed class EncyclopediaHeroPageBattleRecordPrefab : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Append;

    [PrefabExtensionText(true)]
    public string Text => """
        <DummyRoot>
        <EncyclopediaDivider MarginTop="30" IsVisible="@WipHasBattleRecord" Parameter.Title="@WipBattleRecordsText" Parameter.ItemList="..\WipBattleRecordList" />
        <ListPanel Id="WipBattleRecordList" DoNotAcceptEvents="true" WidthSizePolicy="StretchToParent" HeightSizePolicy="CoverChildren" StackLayout.LayoutMethod="VerticalTopToBottom" MarginTop="10" MarginLeft="30" MarginRight="25" IsVisible="@WipHasBattleRecord">
          <Children>
            <ListPanel DoNotAcceptEvents="true" WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" MarginTop="3">
              <Children>
                <RichTextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Bottom" Brush="Encyclopedia.Stat.DefinitionText" Text="@WipDefeatedLabel" MarginRight="5" />
                <RichTextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Bottom" Brush="Encyclopedia.Stat.ValueText" Text="@WipDefeatedValue" />
              </Children>
            </ListPanel>
            <ListPanel DoNotAcceptEvents="true" WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" MarginTop="3" IsVisible="@WipHasBattles">
              <Children>
                <RichTextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Bottom" Brush="Encyclopedia.Stat.DefinitionText" Text="@WipBattlesLabel" MarginRight="5" />
                <RichTextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Bottom" Brush="Encyclopedia.Stat.ValueText" Text="@WipBattlesValue" />
              </Children>
            </ListPanel>
            <ListPanel DoNotAcceptEvents="true" WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" MarginTop="3" IsVisible="@WipHasLargestVictory">
              <Children>
                <RichTextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Bottom" Brush="Encyclopedia.Stat.DefinitionText" Text="@WipLargestVictoryLabel" MarginRight="5" />
                <RichTextWidget WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Bottom" Brush="Encyclopedia.Stat.ValueText" Text="@WipLargestVictoryValue" />
              </Children>
            </ListPanel>
          </Children>
        </ListPanel>
        </DummyRoot>
        """;
}
