using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.LogEntries;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using WanderersInParties.Behaviors;
using WanderersInParties.Core;

namespace WanderersInParties.UI;

// One service event shown in the hero page's history. Display only: never added to the game's log history, so saves never hold it.
internal sealed class ServiceHistoryLog(Hero hero, ServiceEvent serviceEvent, Hero? lord, Clan clan) : IEncyclopediaLog
{
    public CampaignTime GameTime => CampaignTime.Days(serviceEvent.Day);

    public bool IsVisibleInEncyclopediaPageOf(MBObjectBase obj) => obj == hero;

    public TextObject GetEncyclopediaText()
    {
        TextObject wanderer = hero.EncyclopediaLinkWithName;
        TextObject clanLink = clan.EncyclopediaLinkWithName;
        TextObject lordLink = (lord ?? clan.Leader)?.EncyclopediaLinkWithName ?? clanLink;
        return serviceEvent.Kind switch
        {
            ServiceEventKind.Hired => Texts.HistoryHired(hero.IsFemale, wanderer, lordLink, clanLink),
            ServiceEventKind.Promoted => Texts.PromotionMessage(lordLink, wanderer, clanLink),
            _ => Texts.DepartureMessage(wanderer, clanLink),
        };
    }
}
