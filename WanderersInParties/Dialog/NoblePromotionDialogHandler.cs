using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Core;

namespace WanderersInParties.Dialog
{
    public class NoblePromotionDialogHandler
    {
        private readonly MCMSettings _settings;

        public NoblePromotionDialogHandler(MCMSettings settings)
        {
            _settings = settings;
        }

        public void RegisterDialogs(CampaignGameStarter game)
        {
            if (!_settings.EnableMakeNobleDialogue)
                return;

            AddPromotionRootDialog(game);
            AddPromotionMenuPrompt(game);
            AddPromotionOptions(game);
            AddPromotionConfirmation(game);
        }

        private void AddPromotionRootDialog(CampaignGameStarter game)
        {
            game.AddPlayerLine(
                "wp_comp_promote_root",
                "hero_main_options",
                "wp_comp_promote_menu",
                "{=wp_comp_promote_root}I want you to be made a noble.",
                CanPromoteToNoble,
                null,
                50,
                null,
                null
            );
        }

        private bool CanPromoteToNoble()
        {
            var hero = Hero.OneToOneConversationHero;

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
                "wp_promote_npc",
                "wp_comp_promote_menu",
                "wp_comp_promote_menu",
                "{=wp_promote_npc}Are you sure, my Lord?",
                null,
                null,
                40,
                null
            );
        }

        private void AddPromotionOptions(CampaignGameStarter game)
        {
            // Confirm promotion
            game.AddPlayerLine(
                "wp_promote_confirm",
                "wp_comp_promote_menu",
                "wp_promote_done",
                "{=wp_promote_confirm}Rise up—henceforth you are a noble of my realm!",
                null,
                null,
                40,
                null,
                null
            );

            // Cancel
            game.AddPlayerLine(
                "wp_promote_cancel",
                "wp_comp_promote_menu",
                "lord_pretalk",
                "{=wp_promote_cancel}On second thought, never mind.",
                null,
                null,
                40,
                null,
                null
            );
        }

        private void AddPromotionConfirmation(CampaignGameStarter game)
        {
            game.AddDialogLine(
                "wp_promote_done",
                "wp_promote_done",
                "lord_pretalk",
                "{=wp_promote_done}Thank you my lord, I won't disappoint you.",
                () => true,
                OnPromotionConfirmed,
                100,
                null
            );
        }

        private void OnPromotionConfirmed()
        {
            var npc = Hero.OneToOneConversationHero;

            if (npc == null)
                return;

            if (npc.IsPlayerCompanion)
            {
                npc.CompanionOf = null;
            }

            if (_settings.ChangeName)
            {
                npc.SetName(npc.FirstName, npc.FirstName);
            }

            npc.Clan = Clan.PlayerClan;
            npc.SetNewOccupation(Occupation.Lord);
        }
    }
}