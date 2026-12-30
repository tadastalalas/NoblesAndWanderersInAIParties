using TaleWorlds.CampaignSystem;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A wanderer who dislikes you (relation -20 or worse), or who left your clan in anger less than a year ago, refuses to be hired | gate: always | dialogue line above vanilla's hire answer
internal class HireRefusalDialogHandler
{
    private const string RefusalId = "wip_companion_hire_refuse";

    internal void RegisterDialogs(CampaignGameStarter game)
    {
        game.AddDialogLine(
            RefusalId,
            VanillaIds.CompanionHireToken,
            VanillaIds.LordPretalkToken,
            Texts.Ids.HireRefusal,
            wip_companion_hire_refuse_on_condition,
            null,
            Balance.Dialogs.HireRefusalPriority);
    }

    private static bool wip_companion_hire_refuse_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        return wanderer != null && Hero.MainHero != null && HiringPrice.Refuses(wanderer, Hero.MainHero);
    }
}
