using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// Mirrors HeroSpawnCampaignBehavior.GetHeroPartyCommandScore / CalculateScoreToCreateParty (private in vanilla).
// Vanilla spawns a lord party only when hero score + clan score > Balance.VanillaScores.SpawnThreshold.
internal static class VanillaScores
{
    internal static readonly Comparison<Hero> ByCommandScoreDesc =
        (a, b) => HeroPartyCommandScore(b).CompareTo(HeroPartyCommandScore(a));

    internal static float HeroPartyCommandScore(Hero h) =>
        CommandSkillScore(h)
        + (h.Clan?.Leader == h ? Balance.VanillaScores.ClanLeaderBonus : 0f)
        + (h.GovernorOf == null ? Balance.VanillaScores.NotGovernorBonus : 0f)
        + (h.IsNoncombatant ? Balance.VanillaScores.NoncombatantPenalty : 0f);

    // The skill part of it.
    internal static float CommandSkillScore(Hero h) =>
        Balance.VanillaScores.TacticsWeight * h.GetSkillValue(DefaultSkills.Tactics)
        + Balance.VanillaScores.LeadershipWeight * h.GetSkillValue(DefaultSkills.Leadership)
        + h.GetSkillValue(DefaultSkills.Scouting)
        + h.GetSkillValue(DefaultSkills.Steward)
        + h.GetSkillValue(DefaultSkills.OneHanded)
        + h.GetSkillValue(DefaultSkills.TwoHanded)
        + h.GetSkillValue(DefaultSkills.Polearm)
        + h.GetSkillValue(DefaultSkills.Riding);

    internal static float ClanPartyScore(Clan c) =>
        c.Fiefs.Count * Balance.VanillaScores.PerFief
        - c.WarPartyComponents.Count * Balance.VanillaScores.PerWarParty
        + c.Gold * Balance.VanillaScores.PerGold
        + (c.IsMinorFaction ? Balance.VanillaScores.MinorFactionBonus : 0f)
        + (c.WarPartyComponents.Count > 0 ? 0f : Balance.VanillaScores.NoWarPartyBonus);

    internal static bool CanSpawnParty(Hero h, float clanScore) =>
        HeroPartyCommandScore(h) + clanScore > Balance.VanillaScores.SpawnThreshold;
}
