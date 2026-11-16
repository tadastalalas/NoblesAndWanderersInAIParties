namespace WanderersInParties.Data;

// Which clan party a wanderer or noble joins. Same order as the MCM dropdown (MCM saves the index).
public enum PartyMode
{
    Random = 0,
    FewestTroops = 1,
    FewestHeroes = 2,
    ClanLeaderParty = 3,
    BestRelation = 4,
    HiringParty = 5,
}
