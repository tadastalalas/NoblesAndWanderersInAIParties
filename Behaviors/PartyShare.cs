using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// How many of the clan's wanderers one party may hold: ceil(companion limit ÷ war parties), twice that for the clan leader's party.
internal static class PartyShare
{
    internal static int GetShare(Clan clan, MobileParty party)
    {
        int parties = clan.WarPartyComponents.Count;
        if (parties < 1) parties = 1;
        int limit = clan.CompanionLimit;
        int share = (limit + parties - 1) / parties;
        return party.LeaderHero != null && party.LeaderHero == clan.Leader ? share * Balance.Hiring.LeaderPartyShareFactor : share;
    }

    internal static int CountWanderers(MobileParty party, Clan clan)
    {
        int count = 0;
        TroopRoster roster = party.MemberRoster;
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject c = roster.GetCharacterAtIndex(i);
            if (c.IsHero && c.HeroObject != null && c.HeroObject.IsWanderer && c.HeroObject.CompanionOf == clan) count++;
        }
        return count;
    }

    internal static bool HasRoom(MobileParty party, Clan clan) => CountWanderers(party, clan) < GetShare(clan, party);
}
