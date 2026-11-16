using Bannerlord.UIExtenderEx.Attributes;
using Bannerlord.UIExtenderEx.Prefabs2;

namespace WanderersInParties.UI;

// WIP-FEATURE: Clan screen "Follow me" toggle for clan members in the main party | gate: always (shown only for eligible heroes)
[PrefabExtension("ClanMembers", "descendant::Widget[@DataSource='{CurrentSelectedMember}']/Children/Widget[1]/Children/Widget[@IsVisible='@IsPregnant']")]
public sealed class ClanMembersFollowTogglePrefab : PrefabExtensionInsertPatch
{
    public override InsertType Type => InsertType.Append;

    [PrefabExtensionText]
    public string Text => """
        <ButtonWidget DoNotPassEventsToChildren="true" WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" HorizontalAlignment="Left" VerticalAlignment="Top" MarginLeft="20" MarginTop="20" IsVisible="@WipCanFollow" Command.Click="ExecuteWipToggleFollow" Command.HoverBegin="ExecuteWipBeginHint" Command.HoverEnd="ExecuteWipEndHint" UpdateChildrenStates="true" GamepadNavigationIndex="0">
          <Children>
            <ListPanel DoNotAcceptEvents="true" WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" StackLayout.LayoutMethod="HorizontalLeftToRight" UpdateChildrenStates="true">
              <Children>
                <BrushWidget DoNotAcceptEvents="true" WidthSizePolicy="Fixed" HeightSizePolicy="Fixed" SuggestedWidth="26" SuggestedHeight="26" VerticalAlignment="Center" Brush="SPOptions.Checkbox.Empty.Button">
                  <Children>
                    <ImageWidget DoNotAcceptEvents="true" WidthSizePolicy="StretchToParent" HeightSizePolicy="StretchToParent" Brush="SPOptions.Checkbox.Full.Button" IsVisible="@WipIsFollowing" />
                  </Children>
                </BrushWidget>
                <TextWidget DoNotAcceptEvents="true" WidthSizePolicy="CoverChildren" HeightSizePolicy="CoverChildren" VerticalAlignment="Center" MarginLeft="8" Brush="Clan.Stat.Name.Text" Text="@WipFollowText" />
              </Children>
            </ListPanel>
          </Children>
        </ButtonWidget>
        """;
}