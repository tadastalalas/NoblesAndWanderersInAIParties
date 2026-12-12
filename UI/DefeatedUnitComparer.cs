using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encyclopedia;
using TaleWorlds.CampaignSystem.Encyclopedia.Pages;
using WanderersInParties.Behaviors;

namespace WanderersInParties.UI;

// WIP-FEATURE: "Defeated" sort on the encyclopedia troop list | gate: always
public sealed class DefeatedUnitComparer : DefaultEncyclopediaUnitPage.EncyclopediaListUnitComparer
{
    private static readonly Func<CharacterObject, CharacterObject, int> Comparison = (c1, c2) => Defeated(c1).CompareTo(Defeated(c2));

    public override int Compare(EncyclopediaListItem x, EncyclopediaListItem y) => CompareUnits(x, y, Comparison);

    public override string GetComparedValueText(EncyclopediaListItem item) =>
        item.Object is CharacterObject character ? Defeated(character).ToString() : string.Empty;

    private static int Defeated(CharacterObject character) => BattleRecordsBehavior.Instance?.GetDefeatedTotal(character) ?? 0;
}
