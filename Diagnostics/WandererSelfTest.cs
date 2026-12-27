using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using WanderersInParties.Behaviors;
using WanderersInParties.Compat;
using WanderersInParties.Core;
using WanderersInParties.Patches;

namespace WanderersInParties.Diagnostics;

// Plays the game's real conversations with hired wanderers without a screen, and breaks and repairs a few of them.
// Changes the campaign: only for a save that is thrown away. Used by ConsoleCommands.
internal static class WandererSelfTest
{
    private const int MaxTalkSteps = 40;
    private const int RepairCaseCount = 4;

    private const string CaptureLine = "talk_lord_defeat_to_lord_capture";
    private const string ReleaseLine = "talk_lord_defeat_to_lord_release";
    private const string ReleaseNoncombatantLine = "talk_lord_defeat_to_lord_release_noncom";
    private const string LiberateLine = "liberate_hero_3";
    private const string ReprisonLine = "liberate_hero_4";
    private const string ReprisonFinalLine = "liberate_hero_9";

    private static readonly AccessTools.FieldRef<Hero, bool> HasMet = AccessTools.FieldRefAccess<Hero, bool>("_hasMet");
#pragma warning disable BHA0006 // False alarm: stateMap is Dictionary<string, int> in every supported version.
    private static readonly AccessTools.FieldRef<ConversationManager, Dictionary<string, int>> Tokens =
        AccessTools.FieldRefAccess<ConversationManager, Dictionary<string, int>>("stateMap");
#pragma warning restore BHA0006
    private static readonly MethodInfo? NeedsToActivateSetter =
        AccessTools.PropertySetter(typeof(ConversationManager), nameof(ConversationManager.NeedsToActivateForMapConversation));

    private static int _passed;
    private static List<string> _failures = [];

    internal static int Passed => _passed;
    internal static List<string> Failures => _failures;

    internal static int Run()
    {
        _passed = 0;
        _failures = [];

        List<Hero> wanderers = FindTestWanderers();
        int withHistory = wanderers.FindIndex(h => ServiceRecordsBehavior.Instance?.GetHistory(h).Count > 0);
        if (withHistory >= 0)
            (wanderers[withHistory], wanderers[wanderers.Count - 1]) = (wanderers[wanderers.Count - 1], wanderers[withHistory]);

        int talkCount = Math.Max(wanderers.Count - RepairCaseCount, 0);
        for (int i = 0; i < talkCount; i++)
        {
            Hero hero = wanderers[i];
            Guard(hero, "conversations", () => TestTalks(hero));
        }

        if (wanderers.Count >= RepairCaseCount) TestRepairs(wanderers, talkCount);
        else _failures.Add($"Only {wanderers.Count} free hired wanderers found; the repair tests need {RepairCaseCount}.");

        WanderersInPartiesBehavior.Instance?.RepairWanderers();
        return wanderers.Count;
    }

    // One hero's exception is a failure of his test, not the end of the whole run.
    private static void Guard(Hero hero, string test, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            WipLog.Error($"Self test: {test} of {hero.Name} ({hero.StringId}) stopped", e);
            Report(hero, test, $"{e.GetType().Name}: {e.Message}");
        }
    }

    // Hired AI wanderers who can be moved now.
    internal static List<Hero> FindTestWanderers()
    {
        List<Hero> result = [];
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (ClanRules.IsHiredAiWanderer(h) && !h.IsChild && !h.IsPartyLeader && h.GovernorOf == null && EligibilityChecker.CanTransferHero(h)
                && WanderersInPartiesBehavior.Instance?.IsLeaving(h) != true
                && FindPrison(h) != null && !IsCaptorBusy(h) && !BellumCompat.IsHostage(h))
                result.Add(h);
        }
        return result;
    }

    #region Talks
    private static void TestTalks(Hero hero)
    {
        // Every opening answer of the player, in a prison.
        int openings = 1;
        for (int opening = 0; opening < openings; opening++)
        {
            PutInPrison(hero);
            HasMet(hero) = false;
            string? error = Talk(hero, ConversationContext.Default, opening, [], out bool menu, out int count);
            openings = Math.Max(openings, count);
            Report(hero, $"unmet in a prison, answer {opening + 1}", error ?? (menu ? null : "the talk closed before the main options"));
        }

        PutInPrison(hero);
        HasMet(hero) = true;
        Report(hero, "met, in a prison", Talk(hero, ConversationContext.Default, 0, [], out _, out _));

        TestCapturedTalk(hero, met: false);
        TestCapturedTalk(hero, met: true);
        TestFreedTalk(hero, met: false);
        TestFreedTalk(hero, met: true);
        SetFree(hero);
    }

    // Right after the battle, before the player decides.
    private static void TestCapturedTalk(Hero hero, bool met)
    {
        string name = met ? "met, defeated" : "unmet, defeated";

        PutNowhere(hero);
        HasMet(hero) = met;
        string? error = Talk(hero, ConversationContext.CapturedLord, 0, [CaptureLine], out _, out _);
        Report(hero, name + ", taken prisoner", error ?? (hero.PartyBelongedToAsPrisoner == PartyBase.MainParty ? null : "not the player's prisoner"));

        PutNowhere(hero);
        HasMet(hero) = met;
        error = Talk(hero, ConversationContext.CapturedLord, 0, [ReleaseLine, ReleaseNoncombatantLine], out _, out _);
        WanderersInPartiesBehavior.Instance?.RepairWanderers();
        Report(hero, name + ", let go", error ?? (hero.IsPrisoner ? "still a prisoner" : ContractService.IsInLimbo(hero) ? "left nowhere on the map" : null));
    }

    // Found in the prison of a defeated party. Vanilla repeats the talk while he stays someone else's prisoner.
    private static void TestFreedTalk(Hero hero, bool met)
    {
        string name = met ? "met, found as a prisoner" : "unmet, found as a prisoner";
        TestFreedTalk(hero, met, name + ", freed", [LiberateLine]);
        TestFreedTalk(hero, met, name + ", kept", [ReprisonLine, ReprisonFinalLine]);
    }

    private static void TestFreedTalk(Hero hero, bool met, string name, string[] picks)
    {
        PutInPrison(hero);
        HasMet(hero) = met;
        string? error = Talk(hero, ConversationContext.FreeOrCapturePrisonerHero, 0, picks, out _, out _);
        bool repeats = hero.IsPrisoner && hero.PartyBelongedToAsPrisoner != PartyBase.MainParty;
        Report(hero, name, error ?? (repeats ? "the talk would start again without end" : null));
    }

    // Null = fine: every line got an answer until the main options showed or the talk closed.
    private static string? Talk(Hero hero, ConversationContext context, int opening, string[] picks, out bool reachedMenu, out int openings)
    {
        reachedMenu = false;
        openings = 0;
        ConversationManager manager = Campaign.Current.ConversationManager;
        int stuckBefore = ConversationManagerPatch.StuckTalks;
        string last = "the start";
        try
        {
            Campaign.Current.CurrentConversationContext = context;
            manager.SetupAndStartMapConversation(null, new MapConversationAgent(hero.CharacterObject), new MapConversationAgent(CharacterObject.PlayerCharacter));
            int menu = Tokens(manager)[VanillaIds.HeroMainOptionsToken];

            for (int step = 0; step < MaxTalkSteps; step++)
            {
                if (ConversationManagerPatch.StuckTalks != stuckBefore) return $"STUCK after {last}";
                if (!manager.IsConversationInProgress || manager.IsConversationEnded()) return null;

                manager.GetPlayerSentenceOptions();
                List<ConversationSentenceOption> options = manager.CurOptions;
                if (options.Count == 0)
                {
                    manager.ContinueConversation();
                    continue;
                }

                int choice = Choose(options, picks, openings == 0 ? opening : 0);
                if (openings == 0) openings = options.Count;
                if (choice < 0) return $"no usable answer after {last}";
                if (manager.ActiveToken == menu)
                {
                    reachedMenu = true;
                    return null;
                }

                last = options[choice].Id;
                manager.DoOption(choice);
            }
            return $"no end after {MaxTalkSteps} lines, last {last}";
        }
        catch (Exception e)
        {
            WipLog.Error($"Self test: the talk with {hero.Name} ({hero.StringId}) failed after {last}", e);
            return $"{e.GetType().Name} after {last}: {e.Message}";
        }
        finally
        {
            if (manager.IsConversationInProgress) manager.EndConversation();
            Campaign.Current.CurrentConversationContext = ConversationContext.Default;
            // Set for a map talk; vanilla would start the next scene's conversation by it.
            NeedsToActivateSetter?.Invoke(manager, [false]);
        }
    }

    // The wanted line, else the one at the wanted place, else the first the player can click. -1 = none.
    private static int Choose(List<ConversationSentenceOption> options, string[] picks, int wanted)
    {
        int first = -1;
        for (int i = 0; i < options.Count; i++)
        {
            if (!options[i].IsClickable) continue;
            if (Array.IndexOf(picks, options[i].Id) >= 0) return i;
            if (first < 0 || i == wanted) first = i;
        }
        return first;
    }
    #endregion

    #region Repairs
    private static void TestRepairs(List<Hero> wanderers, int start)
    {
        WanderersInPartiesBehavior? behavior = WanderersInPartiesBehavior.Instance;
        if (behavior == null) return;

        int next = start;
        TestRepair(wanderers[next++], "repair: prisoner who lost his clan", IsHome, hero =>
        {
            PutInPrison(hero);
            hero.CompanionOf = null;
            behavior.RepairWanderers();
        });
        TestRepair(wanderers[next++], "repair: taken prisoner without a clan", IsHome, hero =>
        {
            PutNowhere(hero);
            hero.CompanionOf = null;
            TakePrisonerAction.Apply(FindPrison(hero)!, hero);
            behavior.Contracts.OnTick(0f);
        });
        TestRepair(wanderers[next++], "repair: nowhere on the map, hired", hero => hero.IsFugitive, hero =>
        {
            PutNowhere(hero);
            behavior.RepairWanderers();
        });

        // Without a clan, only a wanderer with a recorded service is ours to move.
        Hero last = wanderers[next];
        const string lastTest = "repair: nowhere on the map, no clan";
        if (ServiceRecordsBehavior.Instance?.GetHistory(last).Count is not > 0)
        {
            Report(last, lastTest, "not tested: he has no service history");
            return;
        }
        TestRepair(last, lastTest, IsHome, hero =>
        {
            PutNowhere(hero);
            hero.CompanionOf = null;
            behavior.RepairWanderers();
        });
    }

    private static void TestRepair(Hero hero, string test, Predicate<Hero> repaired, Action<Hero> breakAndRepair) =>
        Guard(hero, test, () =>
        {
            breakAndRepair(hero);
            Report(hero, test, repaired(hero) ? null : Describe(hero));
        });

    private static bool IsHome(Hero hero) => !hero.IsPrisoner && hero.PartyBelongedToAsPrisoner == null && hero.CurrentSettlement != null;

    private static string Describe(Hero hero) =>
        $"state {hero.HeroState}, prisoner of {hero.PartyBelongedToAsPrisoner?.Name}, settlement {hero.CurrentSettlement?.Name}, clan {hero.Clan?.Name}";
    #endregion

    #region Setup
    internal static void PutInPrison(Hero hero)
    {
        SetFree(hero);
        TakePrisonerAction.Apply(FindPrison(hero)!, hero);
    }

    // The state of a captured hero in the talk after a battle: active, in no party and no settlement.
    internal static void PutNowhere(Hero hero)
    {
        SetFree(hero);
        hero.PartyBelongedTo?.MemberRoster.RemoveTroop(hero.CharacterObject);
        if (hero.CurrentSettlement != null) LeaveSettlementAction.ApplyForCharacterOnly(hero);
        hero.ChangeState(Hero.CharacterStates.Active);
    }

    private static void SetFree(Hero hero)
    {
        if (hero.IsPrisoner || hero.PartyBelongedToAsPrisoner != null)
            EndCaptivityAction.ApplyByEscape(hero, null, showNotification: false);
    }

    private static bool IsCaptorBusy(Hero hero)
    {
        PartyBase? captor = hero.PartyBelongedToAsPrisoner;
        return captor != null && (captor.MapEvent != null || captor.SiegeEvent != null);
    }

    // A town at war with him, else any town; never one in a battle or siege.
    private static PartyBase? FindPrison(Hero hero)
    {
        PartyBase? any = null;
        MBReadOnlyList<Town> towns = Town.AllTowns;
        for (int i = 0; i < towns.Count; i++)
        {
            Settlement settlement = towns[i].Settlement;
            if (settlement.IsUnderSiege || settlement.Party.MapEvent != null) continue;
            if (hero.MapFaction != null && settlement.MapFaction.IsAtWarWith(hero.MapFaction)) return settlement.Party;
            any ??= settlement.Party;
        }
        return any;
    }
    #endregion

    private static void Report(Hero hero, string test, string? error)
    {
        if (error == null)
        {
            _passed++;
            return;
        }

        string line = $"{hero.Name} ({hero.StringId}), {test}: {error}";
        _failures.Add(line);
        WipLog.Error("Self test failed: " + line);
    }
}
