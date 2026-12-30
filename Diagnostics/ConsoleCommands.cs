using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;

namespace WanderersInParties.Diagnostics;

// Test commands for the developer console (cheat mode only). They change the campaign: use a save you throw away.
internal static class ConsoleCommands
{
    private const string CommandGroup = "wanderers";
    private const string TestCommand = "test";
    private const string TalkCommand = "talk";
    private const string ReleaseCommand = "release";
    private const string AngerArgument = "anger";
    private const string ReleaseUsage = "Usage: " + CommandGroup + "." + ReleaseCommand + " <name or id of an employed wanderer> [" + AngerArgument + "]";
    private const string PrisonArgument = "prison";
    private const string CapturedArgument = "captured";
    private const string FreedArgument = "freed";
    private const string TalkUsage = "Usage: " + CommandGroup + "." + TalkCommand + " " + PrisonArgument + " | " + CapturedArgument + " | " + FreedArgument;
    private const string NoSaveWarning = "This campaign was changed by the test. Do not save it.";
    private const int MaxShownFailures = 15;

    // wanderers.test: plays every prisoner conversation with all hired wanderers and checks the repairs, without a screen.
    [CommandLineFunctionality.CommandLineArgumentFunction(TestCommand, CommandGroup)]
    internal static string Test(List<string> args)
    {
        string? blocked = FindBlocker();
        if (blocked != null) return blocked;

        try
        {
            int wanderers = WandererSelfTest.Run();
            List<string> failures = WandererSelfTest.Failures;
            StringBuilder result = new();
            result.AppendLine(failures.Count == 0 ? "PASS" : "FAIL");
            result.AppendLine($"{wanderers} wanderers, {WandererSelfTest.Passed} checks passed, {failures.Count} failed.");
            for (int i = 0; i < failures.Count && i < MaxShownFailures; i++)
                result.AppendLine("- " + failures[i]);
            if (failures.Count > MaxShownFailures) result.AppendLine("The rest is in the mod's log file.");
            result.Append(NoSaveWarning);
            WipLog.Warn("Self test: " + result);
            return result.ToString();
        }
        catch (Exception e)
        {
            WipLog.Error("Self test stopped", e);
            return $"FAIL: the test stopped with {e.GetType().Name}: {e.Message}. {NoSaveWarning}";
        }
    }

    // wanderers.talk prison|captured|freed: opens the real conversation screen with a hired wanderer the player never met.
    [CommandLineFunctionality.CommandLineArgumentFunction(TalkCommand, CommandGroup)]
    internal static string Talk(List<string> args)
    {
        string? blocked = FindBlocker();
        if (blocked != null) return blocked;

        string scene = args.Count > 0 ? args[0].ToLowerInvariant() : string.Empty;
        if (scene != PrisonArgument && scene != CapturedArgument && scene != FreedArgument) return TalkUsage;

        List<Hero> wanderers = WandererSelfTest.FindTestWanderers();
        if (wanderers.Count == 0) return "No free hired wanderer found.";
        Hero hero = wanderers.GetRandomElement();

        if (scene == CapturedArgument) WandererSelfTest.PutNowhere(hero);
        else WandererSelfTest.PutInPrison(hero);
        AccessTools.FieldRefAccess<Hero, bool>("_hasMet")(hero) = false;

        Campaign.Current.CurrentConversationContext = scene switch
        {
            CapturedArgument => ConversationContext.CapturedLord,
            FreedArgument => ConversationContext.FreeOrCapturePrisonerHero,
            _ => ConversationContext.Default
        };
        CampaignMapConversation.OpenConversation(
            new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty),
            new ConversationCharacterData(hero.CharacterObject, null, noHorse: true, noWeapon: true));
        return $"Talking to {hero.Name} of {hero.Clan?.Name}. Close the console. {NoSaveWarning}";
    }

    // wanderers.release <name> [anger]: what another mod does through WanderersIntegration.RequestRelease.
    [CommandLineFunctionality.CommandLineArgumentFunction(ReleaseCommand, CommandGroup)]
    internal static string Release(List<string> args)
    {
        if (!CampaignCheats.CheckCheatUsage(ref CampaignCheats.ErrorType)) return CampaignCheats.ErrorType;

        List<string> words = new(args);
        bool inAnger = words.Count > 1 && string.Equals(words[words.Count - 1], AngerArgument, StringComparison.OrdinalIgnoreCase);
        if (inAnger) words.RemoveAt(words.Count - 1);
        string name = string.Join(" ", words).Trim();
        if (name.Length == 0) return ReleaseUsage;

        List<Hero> found = [];
        MBReadOnlyList<Hero> heroes = Hero.AllAliveHeroes;
        for (int i = 0; i < heroes.Count; i++)
        {
            Hero h = heroes[i];
            if (!h.IsWanderer || h.Clan == null) continue;
            if (h.StringId == name)
            {
                found.Clear();
                found.Add(h);
                break;
            }
            if (h.Name.ToString().IndexOf(name, StringComparison.CurrentCultureIgnoreCase) >= 0) found.Add(h);
        }

        if (found.Count == 0) return $"No employed wanderer is called {name}.";
        if (found.Count > 1)
        {
            StringBuilder several = new("Several fit, use the id:");
            for (int i = 0; i < found.Count; i++) several.AppendLine().Append($"- {found[i].StringId}: {found[i].Name}, {found[i].Clan?.Name}");
            return several.ToString();
        }

        Clan? clan = found[0].Clan;
        string answer = WanderersIntegration.RequestRelease(CommandGroup, found[0], inAnger);
        return $"{found[0].Name} of {clan?.Name}: {answer}. Now in: {found[0].CurrentSettlement?.Name?.ToString() ?? "no settlement"}.";
    }

    private static string? FindBlocker()
    {
        if (!CampaignCheats.CheckCheatUsage(ref CampaignCheats.ErrorType)) return CampaignCheats.ErrorType;
        if (GameStateManager.Current?.ActiveState is not MapState || PlayerEncounter.Current != null
            || MobileParty.MainParty?.MapEvent != null || Hero.MainHero.IsPrisoner
            || Campaign.Current.ConversationManager.IsConversationInProgress)
            return "Go to the open campaign map first: outside settlements, not in a battle, a conversation or captivity.";
        return null;
    }
}
