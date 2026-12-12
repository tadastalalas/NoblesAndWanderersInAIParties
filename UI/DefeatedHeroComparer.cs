using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encyclopedia;
using TaleWorlds.CampaignSystem.Encyclopedia.Pages;
using WanderersInParties.Behaviors;

namespace WanderersInParties.UI;

// WIP-FEATURE: "Defeated" sort on the encyclopedia hero list | gate: always (heroes the player doesn't know show "???", as vanilla)
public sealed class DefeatedHeroComparer : DefaultEncyclopediaHeroPage.EncyclopediaListHeroComparer
{
    private static readonly Func<Hero, Hero, int> Comparison = (h1, h2) => Defeated(h1).CompareTo(Defeated(h2));

    public override int Compare(EncyclopediaListItem x, EncyclopediaListItem y) => CompareHeroes(x, y, Comparison);

    public override string GetComparedValueText(EncyclopediaListItem item)
    {
        if (item.Object is not Hero hero) return string.Empty;
        return Campaign.Current.Models.InformationRestrictionModel.DoesPlayerKnowDetailsOf(hero)
            ? Defeated(hero).ToString()
            : _missingValue.ToString();
    }

    private static int Defeated(Hero hero) =>
        hero.CharacterObject == null ? 0 : BattleRecordsBehavior.Instance?.GetDefeatedTotal(hero.CharacterObject) ?? 0;
}
