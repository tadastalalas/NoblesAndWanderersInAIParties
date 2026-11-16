using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Hero experience multipliers | gate: setting:EnableHeroXpMultipliers | Postfix: keeps vanilla NaturalLeader 1.2× and any other mod's factor; we only scale it
[HarmonyPatch(typeof(DefaultGenericXpModel), nameof(DefaultGenericXpModel.GetXpMultiplier))]
internal static class DefaultGenericXpModelPatch
{
    // Runs on every Hero.AddSkillXp: hot path, no alloc.
    private static void Postfix(Hero hero, ref float __result)
    {
        if (hero == null || !ModSettings.EnableHeroXpMultipliers) return;
        __result *= GetMultiplier(hero);
    }

    private static float GetMultiplier(Hero hero)
    {
        if (hero == Hero.MainHero) return ModSettings.XpPlayer;
        if (hero.Clan == Clan.PlayerClan) return hero.IsLord ? ModSettings.XpPlayerClanNobles : ModSettings.XpPlayerClanCompanions;
        if (hero.Clan?.IsMinorFaction == true) return ModSettings.XpMercenaries;
        if (hero.IsLord) return ModSettings.XpAiLords;
        if (hero.Occupation == Occupation.Wanderer) return ModSettings.XpAiWanderers;
        return 1f;
    }
}
