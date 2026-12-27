using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: A talk with a captured wanderer can never hang: one without an answer to the player's line is closed (every other talk is only logged) | gate: always | Prefix: notes the current line; Postfix: vanilla does nothing when no line answers the player
[HarmonyPatch(typeof(ConversationManager), nameof(ConversationManager.DoOptionContinue))]
internal static class ConversationManagerPatch
{
    // How often a stuck talk was found in this session. The self test reads it, so the rescue can't hide a failure.
    internal static int StuckTalks { get; private set; }

    private static void Prefix(int ____currentSentence, out int __state) => __state = ____currentSentence;

    private static void Postfix(ConversationManager __instance, int __state, int ____currentSentence,
        List<ConversationSentence> ____sentences, Dictionary<string, int> ___stateMap)
    {
        // An answer moves the talk to another line. Still on the player's own line = nobody answered.
        if (____currentSentence != __state || !__instance.IsConversationInProgress || __instance.IsConversationEnded()) return;
        if (____currentSentence < 0 || ____currentSentence >= ____sentences.Count) return;
        ConversationSentence sentence = ____sentences[____currentSentence];
        if (!sentence.IsPlayer) return;

        try
        {
            // A player line can lead straight to more player lines. The screen asks for them the same way.
            __instance.GetPlayerSentenceOptions();
            if (__instance.CurOptions.Count > 0) return;
            HandleStuckTalk(__instance, sentence, ___stateMap);
        }
        catch (Exception e)
        {
            WipLog.Error("Error while closing a stuck conversation", e);
        }
    }

    private static void HandleStuckTalk(ConversationManager manager, ConversationSentence sentence, Dictionary<string, int> tokens)
    {
        Hero? hero = Hero.OneToOneConversationHero;
        ConversationContext context = Campaign.Current.CurrentConversationContext;
        bool close = hero != null && hero.IsWanderer && !IsWaitingForPlayer()
            && (hero.IsPrisoner || context == ConversationContext.CapturedLord || context == ConversationContext.FreeOrCapturePrisonerHero);

        StuckTalks++;
        WipLog.Warn($"Nobody answers the line \"{sentence.Id}\" (token {FindToken(tokens, sentence.OutputToken)}, context {context}) in the talk with {hero?.Name} "
                    + $"({hero?.StringId}, {hero?.Occupation}, state {hero?.HeroState}, clan {hero?.Clan?.Name}, faction {hero?.MapFaction?.Name}, met {hero?.HasMet}); "
                    + (close ? "closing the talk." : "left as it is."));
        if (!close) return;

        // Vanilla opens this talk again for as long as he is someone else's prisoner, so he goes free, as if released.
        if (context == ConversationContext.FreeOrCapturePrisonerHero && hero!.IsPrisoner)
            EndCaptivityAction.ApplyByReleasedAfterBattle(hero);
        manager.EndConversation();
    }

    // A line can also wait for a screen or a question it opened; the talk goes on when that closes.
    private static bool IsWaitingForPlayer() =>
        InformationManager.IsAnyInquiryActive() || GameStateManager.Current?.ActiveState is not (MapState or MissionState);

    private static string FindToken(Dictionary<string, int> tokens, int index)
    {
        foreach (KeyValuePair<string, int> token in tokens)
        {
            if (token.Value == index) return token.Key;
        }
        return index.ToString();
    }
}
