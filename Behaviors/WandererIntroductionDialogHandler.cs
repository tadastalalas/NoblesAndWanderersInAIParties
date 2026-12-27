using Helpers;
using TaleWorlds.CampaignSystem;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: An unmet wanderer held in a prison introduces himself instead of the conversation getting stuck | gate: always | dialogue line on vanilla's lord introduction, which has no wanderer line
internal class WandererIntroductionDialogHandler
{
    private const string IntroductionId = "wip_wanderer_introduction";

    internal void RegisterDialogs(CampaignGameStarter game)
    {
        game.AddDialogLine(
            IntroductionId,
            VanillaIds.LordIntroductionToken,
            VanillaIds.HeroMainOptionsToken,
            Texts.Ids.WandererIntroduction,
            wip_wanderer_introduction_on_condition,
            null,
            Balance.Dialogs.WandererIntroductionPriority);
    }

    // Vanilla skips its own wanderer meeting for a prisoner and falls back to the lord meeting, whose introduction step
    // has no line for a wanderer of a kingdom clan. No other condition than "a wanderer": without this line the talk hangs.
    private static bool wip_wanderer_introduction_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        if (wanderer == null || !wanderer.IsWanderer) return false;

        StringHelpers.SetCharacterProperties("CONVERSATION_HERO", wanderer.CharacterObject);
        return true;
    }
}
