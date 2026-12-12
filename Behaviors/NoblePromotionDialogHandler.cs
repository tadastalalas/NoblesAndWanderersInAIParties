using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

internal class NoblePromotionDialogHandler
{
    private const string PromoteRootId = "wp_comp_promote_root";
    private const string PromoteNpcId = "wp_promote_npc";
    private const string PromoteConfirmId = "wp_promote_confirm";
    private const string PromoteCancelId = "wp_promote_cancel";
    private const string PromoteDoneId = "wp_promote_done";
    private const string PromoteMenuToken = "wp_comp_promote_menu";
    private const string PromoteDoneToken = "wp_promote_done";

    private readonly PromotionService _promotionService;

    internal NoblePromotionDialogHandler(PromotionService promotionService)
    {
        _promotionService = promotionService;
    }

    internal void RegisterDialogs(CampaignGameStarter game)
    {
        if (!ModSettings.EnableMakeNobleDialogue)
            return;

        AddPromotionRootDialog(game);
        AddPromotionMenuPrompt(game);
        AddPromotionOptions(game);
        AddPromotionConfirmation(game);
    }

    private void AddPromotionRootDialog(CampaignGameStarter game)
    {
        game.AddPlayerLine(
            PromoteRootId,
            VanillaIds.HeroMainOptionsToken,
            PromoteMenuToken,
            Texts.Ids.PromoteRoot,
            CanPromoteToNoble,
            null,
            Balance.Dialogs.PromoteRootPriority,
            null,
            null
        );
    }

    private bool CanPromoteToNoble()
    {
        Hero hero = Hero.OneToOneConversationHero;

        if (hero == null)
            return false;

        if (hero.CompanionOf != Clan.PlayerClan)
            return false;

        if (hero.Occupation == Occupation.Lord)
            return false;

        return true;
    }

    private void AddPromotionMenuPrompt(CampaignGameStarter game)
    {
        game.AddDialogLine(
            PromoteNpcId,
            PromoteMenuToken,
            PromoteMenuToken,
            Texts.Ids.PromoteNpc,
            null,
            null,
            Balance.Dialogs.PromoteMenuPriority,
            null
        );
    }

    private void AddPromotionOptions(CampaignGameStarter game)
    {
        // Confirm promotion
        game.AddPlayerLine(
            PromoteConfirmId,
            PromoteMenuToken,
            PromoteDoneToken,
            Texts.Ids.PromoteConfirm,
            null,
            null,
            Balance.Dialogs.PromoteMenuPriority,
            null,
            null
        );

        // Cancel
        game.AddPlayerLine(
            PromoteCancelId,
            PromoteMenuToken,
            VanillaIds.LordPretalkToken,
            Texts.Ids.PromoteCancel,
            null,
            null,
            Balance.Dialogs.PromoteMenuPriority,
            null,
            null
        );
    }

    private void AddPromotionConfirmation(CampaignGameStarter game)
    {
        game.AddDialogLine(
            PromoteDoneId,
            PromoteDoneToken,
            VanillaIds.LordPretalkToken,
            Texts.Ids.PromoteDone,
            () => true,
            OnPromotionConfirmed,
            Balance.Dialogs.DefaultPriority,
            null
        );
    }

    // Free, no merit or cap; writes the same promotion record as AI promotions (encyclopedia line).
    private void OnPromotionConfirmed()
    {
        Hero npc = Hero.OneToOneConversationHero;

        if (npc == null || Hero.MainHero == null)
            return;

        _promotionService.Promote(npc, Clan.PlayerClan, Hero.MainHero, countsForClanYear: false);
    }
}
