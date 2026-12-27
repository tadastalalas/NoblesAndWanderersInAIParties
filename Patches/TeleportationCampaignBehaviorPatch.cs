using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Behaviors;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: A noncombatant leader of an AI party is replaced by a free lord of the clan, else by its best free hired wanderer; a needed governor stays in his fief | gate: always for lords, setting:WandererPartyLeaders for wanderers, setting:AiGovernors for governors | Prefix: vanilla gives the party to a random free hero of the clan, hired wanderers and governors included. When one of them is a wanderer or a needed governor, or there is none, the choice is made here; nobody: the leader keeps his party. Otherwise vanilla runs unchanged.
[HarmonyPatch(typeof(TeleportationCampaignBehavior), "DailyTickParty")]
internal static class TeleportationCampaignBehaviorPatch
{
    private static bool Prefix(MobileParty mobileParty)
    {
        if (!VanillaReplacesLeader(mobileParty)) return true;

        MBReadOnlyList<Hero> heroes = mobileParty.ActualClan.Heroes;
        List<Hero> lords = [];
        bool skipped = false;
        for (int i = 0; i < heroes.Count; i++)
        {
            if (!IsVanillaCandidate(heroes[i])) continue;
            if (MustNotLead(heroes[i])) skipped = true;
            else lords.Add(heroes[i]);
        }
        if (!skipped && lords.Count > 0) return true;

        Hero oldLeader = mobileParty.LeaderHero;
        Hero? newLeader = lords.Count > 0 ? lords[MBRandom.RandomInt(lords.Count)]
            : mobileParty.IsLordParty ? WandererLeaders.TakeFreeWanderer(mobileParty.ActualClan, inSettlement: false)
            : null;
        if (newLeader == null && !skipped) return true;

        if (newLeader != null)
        {
            mobileParty.RemovePartyLeader();
            MakeHeroFugitiveAction.Apply(oldLeader);
            TeleportHeroAction.ApplyDelayedTeleportToPartyAsPartyLeader(newLeader, mobileParty);
        }

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"{mobileParty.StringId}: noncombatant leader {oldLeader.Name} {(newLeader != null ? "is replaced by " + newLeader.Name : "stays, nobody free may lead")}.");
        return false;
    }

    private static bool MustNotLead(Hero hero) => ClanRules.IsHiredAiWanderer(hero) || GovernorRules.IsNeededInFief(hero);

    // Vanilla's own conditions (1.4.8 and 1.5.7).
    private static bool VanillaReplacesLeader(MobileParty? party) =>
        party != null && party.IsActive && party.Army == null && party.MapEvent == null
        && party.LeaderHero != null && party.LeaderHero.IsNoncombatant
        && party.LeaderHero.DeathMark == KillCharacterAction.KillCharacterActionDetail.None
        && party.ActualClan != null && party.ActualClan != Clan.PlayerClan && party.ActualClan.Leader != party.LeaderHero
        && !party.IsInRaftState && (!party.IsCurrentlyAtSea || party.CurrentSettlement != null);

    private static bool IsVanillaCandidate(Hero hero) => hero.IsActive && hero.IsCommander && hero.PartyBelongedTo == null;
}
