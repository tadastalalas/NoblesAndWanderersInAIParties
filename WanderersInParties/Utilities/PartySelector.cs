using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WanderersInParties.Utilities
{
    public class PartySelector
    {
        private readonly MCMSettings _settings;

        public PartySelector(MCMSettings settings)
        {
            _settings = settings;
        }

        public MobileParty SelectBestPartyForHero(Hero hero, Clan clan)
        {
            var eligibleParties = GetEligibleParties(hero, clan);

            if (eligibleParties.Count == 0)
                return null;

            var availableParties = eligibleParties
                .Where(p => p.Party.PartySizeLimit > p.MemberRoster.TotalManCount)
                .OrderBy(p => p.MemberRoster.TotalManCount)
                .ToList();

            if (availableParties.Count == 0)
                return eligibleParties[MBRandom.RandomInt(eligibleParties.Count)];

            if (availableParties.Count == 1)
                return availableParties[0];

            return SelectByPreference(hero, availableParties);
        }

        private List<MobileParty> GetEligibleParties(Hero hero, Clan clan)
        {
            int heroLimit = GetHeroLimitForType(hero);

            return Campaign.Current.MobileParties
                .Where(p => p.IsActive 
                    && p.IsLordParty 
                    && p.LeaderHero?.Clan == clan
                    && p.MemberRoster.TotalHeroes < heroLimit)
                .ToList();
        }

        private int GetHeroLimitForType(Hero hero)
        {
            if (hero.IsWanderer)
                return _settings.WanderersLimitPerParty;
            
            if (hero.IsLord)
                return _settings.LordsLimitPerParty;

            return int.MaxValue;
        }

        private MobileParty SelectByPreference(Hero hero, List<MobileParty> parties)
        {
            int preferenceMode = hero.IsWanderer 
                ? _settings.WhichParty 
                : _settings.NoblesWhichParty;

            return preferenceMode switch
            {
                1 => parties.OrderBy(p => p.MemberRoster.TotalRegulars).FirstOrDefault(),
                2 => parties.OrderBy(p => p.MemberRoster.TotalHeroes).FirstOrDefault(),
                3 => parties.OrderByDescending(p => p.LeaderHero.IsClanLeader).FirstOrDefault(),
                4 => parties.OrderByDescending(p => p.LeaderHero.GetRelation(hero)).FirstOrDefault(),
                _ => parties[MBRandom.RandomInt(parties.Count)]
            };
        }
    }
}