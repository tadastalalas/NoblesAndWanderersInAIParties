using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.Core;
using TaleWorlds.Library;
using WanderersInParties.Behaviors;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: A governor of an AI clan leaves his fief to lead a party only when someone can replace him | gate: setting:AiGovernors, managed AI clan with at least one war party | Postfix: only when vanilla picked a lord his fief needs, the same choice is made without such lords
// WIP-FEATURE: When no lord can take a new party, the best free hired wanderer gets it | gate: setting:WandererPartyLeaders, managed AI clan | Postfix: vanilla looks only at lords; only its empty (or rejected) result is filled, and vanilla still decides whether the clan gets the party
[HarmonyPatch(typeof(HeroSpawnCampaignBehavior), "GetBestAvailableCommander")]
internal static class HeroSpawnCampaignBehaviorPatch
{
    private static void Postfix(Clan clan, ref Hero? __result)
    {
        if (!ClanRules.IsManaged(clan)) return;

        Hero? choice = __result;
        bool isWanderer = ClanRules.IsHiredAiWanderer(choice);
        if (choice != null && !isWanderer && !GovernorRules.IsNeededInFief(choice)) return;

        Hero? other = null;
        if (choice != null)
        {
            other = FindCommander(clan, mustLead: true);
            if (other == null && !isWanderer) other = FindCommander(clan, mustLead: false);
        }
        other ??= WandererLeaders.FindFreeWanderer(clan);
        if (other == choice) return;

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"[PartyLeaders] {clan.Name}: {(choice == null ? "no lord is free" : choice.Name + (isWanderer ? " is a wanderer" : " is needed in a fief"))}; proposed for a new party: {(other != null ? other.Name + (other.IsLord ? " (lord)" : " (hired wanderer)") : "nobody")}.");
        __result = other;
    }

    // Vanilla's two searches (1.4.8 and 1.5.7): first those who can lead a party, then anyone.
    private static Hero? FindCommander(Clan clan, bool mustLead)
    {
        Hero? best = null;
        float bestScore = 0f;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero hero = heroes[i];
            if (!hero.IsActive || !hero.IsAlive || hero.PartyBelongedTo != null || hero.PartyBelongedToAsPrisoner != null
                || (mustLead && !hero.CanLeadParty())
                || hero.Age <= Campaign.Current.Models.AgeModel.HeroComesOfAge || hero.CharacterObject.Occupation != Occupation.Lord)
                continue;

            float score = VanillaScores.HeroPartyCommandScore(hero);
            if (score <= bestScore || GovernorRules.IsNeededInFief(hero)) continue;
            bestScore = score;
            best = hero;
        }
        return best;
    }
}
