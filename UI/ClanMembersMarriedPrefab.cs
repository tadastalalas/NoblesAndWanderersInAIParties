using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace WanderersInParties.UI;

// WIP-FEATURE: Married companions are marked in the clan screen | gate: always (no couple, no mark)
// Right of vanilla's pregnancy icon (34 wide at 150, 50), built the same way.
[PrefabExtension("ClanMembers", "descendant::Widget[@DataSource='{CurrentSelectedMember}']/Children/Widget[1]/Children/Widget[@IsVisible='@IsPregnant']")]
public sealed class ClanMembersMarriedPrefab : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Append;

    [PrefabExtensionText]
    public string Text => $"""
        <BrushWidget WidthSizePolicy="Fixed" HeightSizePolicy="Fixed" SuggestedWidth="34" SuggestedHeight="34" HorizontalAlignment="Left" VerticalAlignment="Top" PositionXOffset="190" PositionYOffset="50" {CoupleMarks.RingBrush} IsVisible="@WipIsMarried">
          <Children>
            <HintWidget WidthSizePolicy="StretchToParent" HeightSizePolicy="StretchToParent" Command.HoverBegin="ExecuteWipBeginMarriedHint" Command.HoverEnd="ExecuteWipEndMarriedHint" />
          </Children>
        </BrushWidget>
        """;
}
