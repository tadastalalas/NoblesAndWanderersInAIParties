using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// How much a hero helps a fief as its governor: governor perks (the game's own list, War Sails and other mods' perks included)
// that work in that kind of fief, plus Steward, Engineering, Medicine and the fief's own culture (setting:GovernorCulture). The same for lords and wanderers.
internal static class GovernorScore
{
    private static readonly List<PerkObject> Perks = [];
    private static readonly List<GovernorPerkScope> Scopes = [];
    private static Campaign? _campaign;

    // useful: a perk that works here, or enough Steward or Engineering. Culture alone never makes a governor useful.
    internal static float Score(Hero hero, Town town, out bool useful)
    {
        EnsurePerks();
        useful = false;
        float score = 0f;
        for (int i = 0; i < Perks.Count; i++)
        {
            if (!hero.GetPerkValue(Perks[i])) continue;

            GovernorPerkScope scope = Scopes[i];
            if (scope == GovernorPerkScope.SiegeOnly)
            {
                score += town.IsCastle ? Balance.Governors.SiegePerkCastleScore : Balance.Governors.SiegePerkTownScore;
                continue;
            }
            if (!WorksIn(scope, town)) continue;
            score += Balance.Governors.PerkScore;
            useful = true;
        }

        int steward = hero.GetSkillValue(DefaultSkills.Steward);
        int engineering = hero.GetSkillValue(DefaultSkills.Engineering);
        if (steward >= Balance.Governors.MinSteward || engineering >= Balance.Governors.MinEngineering) useful = true;
        if (ModSettings.GovernorCulture && hero.Culture == town.Culture) score += Balance.Governors.SameCultureBonus;

        return score
               + steward * Balance.Governors.StewardWeight
               + engineering * Balance.Governors.EngineeringWeight
               + hero.GetSkillValue(DefaultSkills.Medicine) * Balance.Governors.MedicineWeight;
    }

    internal static bool IsUseful(Hero hero, Town town)
    {
        Score(hero, town, out bool useful);
        return useful;
    }

    private static bool WorksIn(GovernorPerkScope scope, Town town) => scope switch
    {
        GovernorPerkScope.Both => true,
        GovernorPerkScope.CastleOnly => town.IsCastle,
        GovernorPerkScope.TownOnly => town.IsTown,
        GovernorPerkScope.PortTown => town.IsTown && town.Settlement.HasPort,
        GovernorPerkScope.AnyPort => town.Settlement.HasPort,
        GovernorPerkScope.CoastalVillages => HasFishingVillage(town),
        _ => false,
    };

    // The villages War Sails gives fishing parties to (NavalDLC FishingPartyCampaignBehavior.CanHaveFishingParties).
    private static bool HasFishingVillage(Town town)
    {
        MBReadOnlyList<Village> villages = town.Settlement.BoundVillages;
        for (int i = 0; i < villages.Count; i++)
        {
            if (villages[i].VillageType == DefaultVillageTypes.Fisherman && villages[i].Settlement.HasPort) return true;
        }
        return false;
    }

    // Perk objects belong to one campaign.
    private static void EnsurePerks()
    {
        if (_campaign == Campaign.Current) return;

        Perks.Clear();
        Scopes.Clear();
        Dictionary<PerkObject, GovernorPerkScope> vanilla = VanillaExceptions();
        MBReadOnlyList<PerkObject> all = PerkObject.All;
        for (int i = 0; i < all.Count; i++)
        {
            PerkObject perk = all[i];
            if (perk.PrimaryRole != PartyRole.Governor && perk.SecondaryRole != PartyRole.Governor) continue;

            if (!vanilla.TryGetValue(perk, out GovernorPerkScope scope)) scope = WarSailsScope(perk.StringId);
            if (scope == GovernorPerkScope.Ignored) continue;
            Perks.Add(perk);
            Scopes.Add(scope);
        }
        _campaign = Campaign.Current;
    }

    // Every vanilla governor perk that doesn't simply work in towns and castles.
    private static Dictionary<PerkObject, GovernorPerkScope> VanillaExceptions() => new()
    {
        [DefaultPerks.Bow.HunterClan] = GovernorPerkScope.CastleOnly,
        [DefaultPerks.Steward.StiffUpperLip] = GovernorPerkScope.CastleOnly,
        [DefaultPerks.Engineering.MilitaryPlanner] = GovernorPerkScope.CastleOnly,

        [DefaultPerks.Engineering.Carpenters] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Trade.TravelingRumors] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Trade.Tollgates] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Trade.SelfMadeMan] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Trade.GranaryAccountant] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Trade.TradeyardForeman] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Trade.MercenaryConnections] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Riding.Shepherd] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Riding.Breeder] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Athletics.Steady] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Medicine.PerfectHealth] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Charm.PublicSpeaker] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Charm.InBloom] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Charm.YoungAndRespectful] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Charm.MeaningfulFavors] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Charm.Virile] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Charm.MoralLeader] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Roguery.Scarface] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Roguery.WhiteLies] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Roguery.OneOfTheFamily] = GovernorPerkScope.TownOnly,

        // They raise the tariff, and a castle earns no regular one.
        [DefaultPerks.Trade.ContentTrades] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Crossbow.Steady] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Roguery.SaltTheEarth] = GovernorPerkScope.TownOnly,
        [DefaultPerks.Steward.GivingHands] = GovernorPerkScope.TownOnly,

        [DefaultPerks.Athletics.StrongLegs] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Roguery.ArmsDealer] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Roguery.DirtyFighting] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Steward.Gourmet] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Medicine.TriageTent] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Medicine.BattleHardened] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Crossbow.Pavise] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Tactics.OnTheMarch] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Tactics.PickThemOfTheWalls] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Tactics.MakeThemPay] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Engineering.SiegeWorks] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Engineering.DreadfulSieger] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Engineering.SiegeEngineer] = GovernorPerkScope.SiegeOnly,
        [DefaultPerks.Engineering.Salvager] = GovernorPerkScope.SiegeOnly,

        // They need boosted projects, and AI clans never boost one.
        [DefaultPerks.Steward.Relocation] = GovernorPerkScope.Ignored,
        [DefaultPerks.Engineering.Clockwork] = GovernorPerkScope.Ignored,
        [DefaultPerks.Trade.SpringOfGold] = GovernorPerkScope.Ignored,
    };

    // By id: the mod has no reference to the War Sails assembly.
    private static GovernorPerkScope WarSailsScope(string perkId) => perkId switch
    {
        VanillaIds.MasterShipwrightPerk or VanillaIds.SalvagePerk or VanillaIds.ShipwrightsHandPerk or VanillaIds.PortAuthorityPerk
            or VanillaIds.BlessingsOfTheSeaPerk or VanillaIds.NightRaiderPerk => GovernorPerkScope.TownOnly,
        VanillaIds.StreamlinedOperationsPerk or VanillaIds.MerchantPrincePerk or VanillaIds.MerchantFleetPerk => GovernorPerkScope.PortTown,
        VanillaIds.AccuracyTrainingPerk or VanillaIds.NavalFightingTrainingPerk or VanillaIds.FairWindsPerk or VanillaIds.FavorableTidePerk
            => GovernorPerkScope.AnyPort,
        VanillaIds.TheCorsairsEdgePerk or VanillaIds.GhostShipPerk or VanillaIds.MasterAnglerPerk or VanillaIds.TheHelmsmansShieldPerk
            or VanillaIds.RavenEyePerk => GovernorPerkScope.CoastalVillages,
        _ => GovernorPerkScope.Both,
    };
}
