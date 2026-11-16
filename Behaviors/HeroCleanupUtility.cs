using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace WanderersInParties.Behaviors;

internal static class HeroCleanupUtility
{
    internal static bool CleanupHeroRoles(Hero hero)
    {
        if (hero == null) return false;

        MobileParty party = hero.PartyBelongedTo;
        if (party != null && (party.MapEvent != null || party.SiegeEvent != null))
            return false; // never touch rosters mid-battle; caller retries next tick

        RemoveFromGovernor(hero);
        RemoveFromParty(hero);
        RemoveCompanionStatus(hero);
        EnsureBornSettlement(hero);
        PlaceInBornSettlement(hero);
        RemoveFromClan(hero);
        return true;
    }

    private static void RemoveFromGovernor(Hero hero)
    {
        if (hero.GovernorOf != null)
        {
            ChangeGovernorAction.RemoveGovernorOf(hero);
        }
    }

    private static void RemoveFromParty(Hero hero)
    {
        if (hero.PartyBelongedTo == null)
            return;

        MobileParty party = hero.PartyBelongedTo;

        if (party.Army?.LeaderParty == party)
            DisbandArmyAction.ApplyByUnknownReason(party.Army);
        party.Army = null;

        if (party.Party.IsActive && party.Party.LeaderHero == hero)
        {
            party.RemovePartyLeader();
            party.MemberRoster.RemoveTroop(hero.CharacterObject);

            if (party.MemberRoster.TotalManCount == 0)
                DestroyPartyAction.Apply(null, party);
            else
                DisbandPartyAction.StartDisband(party);
        }
        else if (party.IsActive)
        {
            party.MemberRoster.RemoveTroop(hero.CharacterObject);
        }
    }

    private static void RemoveCompanionStatus(Hero hero)
    {
        if (hero.CompanionOf == null) return;
        hero.CompanionOf = null; // RemoveCompanionAction.ApplyByFire raises OnCompanionRemoved → vanilla "has left your clan" popup
    }

    private static void EnsureBornSettlement(Hero hero) =>
        hero.BornSettlement ??= SettlementHelper.FindRandomSettlement(x => x.IsTown);

    private static void PlaceInBornSettlement(Hero hero)
    {
        if (hero == null || !hero.IsAlive) return;
        if (hero.CurrentSettlement != null) return;
        if (hero.PartyBelongedTo != null) return;
        if (hero.PartyBelongedToAsPrisoner != null) return;
        if (hero.BornSettlement == null) return;

        EnterSettlementAction.ApplyForCharacterOnly(hero, hero.BornSettlement);
    }

    private static void RemoveFromClan(Hero hero) => hero.Clan = null;
}
