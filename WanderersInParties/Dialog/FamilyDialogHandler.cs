using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace WanderersInParties.Dialog
{
    public class FamilyDialogHandler
    {
        private readonly MCMSettings _settings;
        private string _selectedFamilyRole = "none";

        public FamilyDialogHandler(MCMSettings settings)
        {
            _settings = settings;
        }

        public void RegisterDialogs(CampaignGameStarter game)
        {
            if (!_settings.EnableMakeFamilyDialogues)
                return;

            AddFamilyRootDialog(game);
            AddFamilyMenuPrompt(game);
            AddFamilyRoleOptions(game);
            AddFamilyConfirmation(game);
        }

        private void AddFamilyRootDialog(CampaignGameStarter game)
        {
            game.AddPlayerLine(
                "wp_family_root",
                "hero_main_options",
                "wp_family_menu",
                "{=wp_family_root}I want to make you part of my family.",
                CanStartFamilyDialog,
                null,
                100,
                null,
                null
            );
        }

        private bool CanStartFamilyDialog()
        {
            var hero = Hero.OneToOneConversationHero;

            if (hero == null || hero.CompanionOf != Clan.PlayerClan)
                return false;

            if (hero.Children.Any(h => h.IsHumanPlayerCharacter))
                return false;

            if (hero.Siblings.Any(h => h.IsHumanPlayerCharacter))
                return false;

            if (Hero.MainHero.Children.Any(h => h == hero))
                return false;

            return true;
        }

        private void AddFamilyMenuPrompt(CampaignGameStarter game)
        {
            game.AddDialogLine(
                "wp_family_menu_npc",
                "wp_family_menu",
                "wp_family_menu",
                "{=wp_family_menu_npc}Very well—how shall I join your family?",
                null,
                null,
                100,
                null
            );
        }

        private void AddFamilyRoleOptions(CampaignGameStarter game)
        {
            // Parent option
            game.AddPlayerLine(
                "wp_family_as_parent",
                "wp_family_menu",
                "wp_family_confirm",
                "{=wp_family_as_parent}…as my parent.",
                null,
                () => _selectedFamilyRole = "parent",
                90,
                null,
                null
            );

            // Sibling option
            game.AddPlayerLine(
                "wp_family_as_sibling",
                "wp_family_menu",
                "wp_family_confirm",
                "{=wp_family_as_sibling}…as my sibling.",
                null,
                () => _selectedFamilyRole = "sibling",
                80,
                CanAddAsSibling,
                null
            );

            // Child option
            game.AddPlayerLine(
                "wp_family_as_child",
                "wp_family_menu",
                "wp_family_confirm",
                "{=wp_family_as_child}…as my child.",
                null,
                () => _selectedFamilyRole = "child",
                70,
                null,
                null
            );

            // Cancel option
            game.AddPlayerLine(
                "wp_family_cancel",
                "wp_family_menu",
                "lord_pretalk",
                "{=wp_family_cancel}Actually, never mind.",
                null,
                null,
                60,
                null,
                null
            );
        }

        private bool CanAddAsSibling(out TextObject explanation)
        {
            explanation = TextObject.GetEmpty();

            var hero = Hero.OneToOneConversationHero;
            var mainHero = Hero.MainHero;

            bool hasNoParents = mainHero.Father == null 
                && mainHero.Mother == null 
                && hero.Father == null 
                && hero.Mother == null;

            if (hasNoParents)
            {
                explanation = new TextObject("{=wp_family_sibling_error}Can't, no parents for both heroes.");
                return false;
            }

            return true;
        }

        private void AddFamilyConfirmation(CampaignGameStarter game)
        {
            game.AddDialogLine(
                "wp_family_confirm",
                "wp_family_confirm",
                "lord_pretalk",
                "{=wp_family_confirm}I am grateful to have become a member of your family",
                null,
                OnFamilyConfirmed,
                100,
                null
            );
        }

        private void OnFamilyConfirmed()
        {
            var npc = Hero.OneToOneConversationHero;

            if (npc == null)
                return;

            AssignFamilyRole(npc, _selectedFamilyRole);
            PromoteToNoble(npc);

            _selectedFamilyRole = "none";
        }

        private void AssignFamilyRole(Hero npc, string role)
        {
            switch (role)
            {
                case "parent":
                    AssignAsParent(npc);
                    break;

                case "sibling":
                    AssignAsSibling(npc);
                    break;

                case "child":
                    AssignAsChild(npc);
                    break;
            }
        }

        private void AssignAsParent(Hero npc)
        {
            if (npc.IsFemale)
                Hero.MainHero.Mother = npc;
            else
                Hero.MainHero.Father = npc;
        }

        private void AssignAsSibling(Hero npc)
        {
            if (Hero.MainHero.Father != null)
            {
                npc.Father = Hero.MainHero.Father;
            }
            else if (npc.Father != null)
            {
                Hero.MainHero.Father = npc.Father;
            }

            if (Hero.MainHero.Mother != null)
            {
                npc.Mother = Hero.MainHero.Mother;
            }
            else if (npc.Mother != null)
            {
                Hero.MainHero.Mother = npc.Mother;
            }

            if (npc.Mother != Hero.MainHero.Mother && npc.Father != Hero.MainHero.Father)
            {
                InformationManager.DisplayMessage(
                    new InformationMessage(
                        new TextObject("{=wp_family_sibling_error}Can't, no parents for both heroes.").ToString()
                    )
                );
            }
        }

        private void AssignAsChild(Hero npc)
        {
            if (Hero.MainHero.IsFemale)
                npc.Mother = Hero.MainHero;
            else
                npc.Father = Hero.MainHero;
        }

        private void PromoteToNoble(Hero npc)
        {
            if (npc.IsPlayerCompanion)
            {
                npc.CompanionOf = null;
            }

            if (_settings.ChangeName)
            {
                npc.SetName(npc.FirstName, npc.FirstName);
            }

            npc.Clan = Clan.PlayerClan;

            if (npc.Occupation != Occupation.Lord)
            {
                npc.SetNewOccupation(Occupation.Lord);
            }
        }
    }
}