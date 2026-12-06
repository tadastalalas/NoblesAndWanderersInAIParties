using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Models;

// WIP-FEATURE: Hero experience multipliers | gate: setting:EnableHeroXpMultipliers | Wrapper: wraps the active GenericXpModel (Default, StoryMode or another mod's), so vanilla NaturalLeader 1.2× and other mods' factors stay; we only scale the result
internal class WipGenericXpModel : GenericXpModel
{
    // Runs on every Hero.AddSkillXp: hot path, no alloc.
    public override float GetXpMultiplier(Hero hero)
    {
        float result = BaseModel.GetXpMultiplier(hero);
        if (hero == null || !ModSettings.EnableHeroXpMultipliers) return result;
        return result * GetMultiplier(hero);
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
