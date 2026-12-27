using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: AI clans appoint governors who help the fief (lords and hired wanderers by the same score), call idle riders back to an empty fief and pay their wanderer governors a daily wage | gate: setting:AiGovernors, managed AI clan (+ setting:WandererGovernors for wanderers)
internal class GovernorService
{
    private Clan? _lastClan;
    private CampaignTime _lastTime;
    private bool _lastResult;

    // Runs once per clan and day: our own daily clan tick comes first (so nobody needed as a governor joins a party), then vanilla's,
    // which the patch replaces. False = vanilla chooses for this clan.
    internal bool TryUpdate(Clan clan)
    {
        if (!GovernorRules.IsActiveFor(clan)) return false;
        if (clan == _lastClan && _lastTime == CampaignTime.Now) return _lastResult;

        _lastClan = clan;
        _lastTime = CampaignTime.Now;
        try
        {
            Update(clan);
            _lastResult = true;
        }
        catch (Exception e)
        {
            WipLog.Error($"Error while appointing governors of {clan.Name}", e);
            _lastResult = false;
        }
        return _lastResult;
    }

    // Each pass goes through the fiefs, the most valuable first. A fief under attack is left alone.
    private static void Update(Clan clan)
    {
        if (clan.Fiefs.Count == 0) return;

        List<Town> fiefs = GetFiefsByValue(clan);
        for (int i = 0; i < fiefs.Count; i++)
        {
            if (!GovernorRules.IsOpen(fiefs[i])) continue;
            Hero? best = FindBestFree(clan, fiefs[i], out float score);
            if (best != null) Appoint(fiefs[i], best, score, "free");
        }

        NobleProtection protection = new(clan);
        for (int i = 0; i < fiefs.Count; i++)
        {
            if (!GovernorRules.IsOpen(fiefs[i])) continue;
            Hero? best = FindBestRider(clan, fiefs[i], protection, out float score);
            if (best != null) Appoint(fiefs[i], best, score, "called back from " + best.PartyBelongedTo.StringId);
        }

        for (int i = 0; i < fiefs.Count; i++)
        {
            Hero? current = fiefs[i].Governor;
            if (current == null || !GovernorRules.IsSafe(fiefs[i])) continue;
            Hero? rival = FindBestFree(clan, fiefs[i], out float score);
            if (rival != null && score * Balance.Governors.RivalFactor > CurrentScore(current, fiefs[i], clan))
                Appoint(fiefs[i], rival, score, "replaces " + current.Name);
        }
    }

    internal static List<Town> GetFiefsByValue(Clan clan)
    {
        List<Town> fiefs = new(clan.Fiefs);
        fiefs.Sort((a, b) => FiefValue(b, clan).CompareTo(FiefValue(a, clan)));
        return fiefs;
    }

    private static float FiefValue(Town town, Clan clan)
    {
        float value = (town.IsTown ? Balance.Governors.TownValue : Balance.Governors.CastleValue)
                      + MathF.Sqrt(town.Prosperity / Balance.Governors.ProsperityDivisor)
                      + town.Settlement.BoundVillages.Count;
        return town.Settlement.Culture == clan.Culture ? value : value * Balance.Governors.ForeignCultureFactor;
    }

    private static Hero? FindBestFree(Clan clan, Town town, out float bestScore)
    {
        Hero? best = null;
        bestScore = 0f;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            if (GovernorRules.IsFreeCandidate(heroes[i], clan)) KeepBetter(heroes[i], clan, town, ref best, ref bestScore);
        }
        return best;
    }

    private static Hero? FindBestRider(Clan clan, Town town, NobleProtection protection, out float bestScore)
    {
        Hero? best = null;
        bestScore = 0f;
        MBReadOnlyList<Hero> heroes = clan.Heroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            if (CanCallBack(heroes[i], clan, protection)) KeepBetter(heroes[i], clan, town, ref best, ref bestScore);
        }
        return best;
    }

    private static void KeepBetter(Hero hero, Clan clan, Town town, ref Hero? best, ref float bestScore)
    {
        float score = ScoreFor(hero, town, clan, out bool useful);
        if (!useful || score <= bestScore) return;
        best = hero;
        bestScore = score;
    }

    // Never the leader of a party.
    private static bool CanCallBack(Hero hero, Clan clan, NobleProtection protection) =>
        EligibilityChecker.IsIdleRider(hero, clan)
        && GovernorRules.CanGovernFor(hero, clan)
        && (hero.IsWanderer || !protection.IsProtected(hero));

    // 0 for a governor who does nothing for the fief, can't govern now (a prisoner) or may no longer (a wanderer, setting off).
    private static float CurrentScore(Hero governor, Town town, Clan clan)
    {
        if (governor.IsWanderer && !ModSettings.WandererGovernors) return 0f;
        if (!Campaign.Current.Models.ClanPoliticsModel.CanHeroBeGovernor(governor)) return 0f;
        float score = ScoreFor(governor, town, clan, out bool useful);
        return useful ? score : 0f;
    }

    private static float ScoreFor(Hero hero, Town town, Clan clan, out bool useful)
    {
        float score = GovernorScore.Score(hero, town, out useful);
        return useful && hero.IsLord && !IsNeededAsCommander(hero, clan) ? score + Balance.Governors.NotNeededBonus : score;
    }

    private static bool IsNeededAsCommander(Hero lord, Clan clan) =>
        !lord.IsNoncombatant
        && clan.WarPartyComponents.Count < Campaign.Current.Models.ClanTierModel.GetPartyLimitForTier(clan, clan.Tier)
        && VanillaScores.CommandSkillScore(lord) >= Balance.Governors.WeakCommandScore;

    // Already in the fief: he takes over at once. Otherwise vanilla sends him there.
    private static void Appoint(Town town, Hero hero, float score, string how)
    {
        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"[Governors] {town.OwnerClan.Name}: {hero.Name} ({(hero.IsWanderer ? "wanderer" : "lord")}, score {score:0}, {how}) for {town.Name}.");
        ChangeGovernorAction.Apply(town, hero);
    }

    // Vanilla pays heroes only while they ride in a party. The clan leader pays a wanderer who governs; a day he can't counts as unpaid.
    internal static void PayWages(Clan clan)
    {
        ServiceRecordsBehavior? records = ServiceRecordsBehavior.Instance;
        Hero? leader = clan.Leader;
        if (records == null || leader == null || !GovernorRules.IsActiveFor(clan) || !ModSettings.WandererGovernors) return;

        MBReadOnlyList<Hero> companions = clan.Companions;
        for (int i = 0; i < companions.Count; i++)
        {
            Hero h = companions[i];
            if (!h.IsAlive || !h.IsWanderer || !GovernorRules.IsOnDuty(h)) continue;

            int wage = h.CharacterObject.TroopWage;
            if (leader.Gold >= wage) GiveGoldAction.ApplyBetweenCharacters(leader, null, wage, disableNotification: true);
            else records.AddUnpaidDay(h);
        }
    }
}
