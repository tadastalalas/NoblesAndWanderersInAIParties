using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Core.ImageIdentifiers;

namespace WanderersInParties.Dialog
{
    public class PartyMemberDialogHandler
    {
        public void RegisterDialogs(CampaignGameStarter game)
        {
            AddPartyMemberRootDialog(game);
            AddPartyMemberPrompt(game);
        }

        private void AddPartyMemberRootDialog(CampaignGameStarter game)
        {
            game.AddPlayerLine(
                "wp_other_hero_root",
                "hero_main_options",
                "wp_other_hero_menu",
                "{=wp_other_hero_root}I want to speak with other member of your party.",
                CanSpeakWithPartyMember,
                ShowPartyMemberSelection,
                100,
                null,
                null
            );
        }

        private bool CanSpeakWithPartyMember()
        {
            if (PlayerEncounter.EncounteredMobileParty == null)
                return false;

            var hero = Hero.OneToOneConversationHero;

            if (hero == null)
                return false;

            var party = hero.PartyBelongedTo;

            if (party == null || party == MobileParty.MainParty)
                return false;

            if (party.MemberRoster.TotalHeroes <= 1)
                return false;

            return true;
        }

        private void AddPartyMemberPrompt(CampaignGameStarter game)
        {
            game.AddDialogLine(
                "wp_other_hero_menu_npc",
                "wp_other_hero_menu",
                "hero_main_options",
                "{=wp_other_hero_menu_npc}Very well – who would you like to talk to?",
                null,
                null,
                100,
                null
            );
        }

        private void ShowPartyMemberSelection()
        {
            var speaker = Hero.OneToOneConversationHero;

            if (speaker == null)
                return;

            var party = speaker.PartyBelongedTo;

            if (party == null)
                return;

            var heroes = party.MemberRoster.GetTroopRoster()
                .Where(h => h.Character.IsHero && h.Character.HeroObject != speaker)
                .Select(h => h.Character.HeroObject)
                .ToList();

            ShowHeroSelectionInquiry(heroes);
        }

        private void ShowHeroSelectionInquiry(List<Hero> heroes)
        {
            var elements = heroes.Select(h => new InquiryElement(
                h.StringId,
                h.Name.ToString(),
                new CharacterImageIdentifier(CharacterCode.CreateFrom(h.CharacterObject)),
                true,
                ""
            )).ToList();

            var inquiryData = new MultiSelectionInquiryData(
                "",
                "",
                elements,
                true,
                1,
                1,
                GameTexts.FindText("str_ok").ToString(),
                GameTexts.FindText("str_cancel").ToString(),
                list => OnHeroSelected(list, heroes),
                _ => { }
            );

            MBInformationManager.ShowMultiSelectionInquiry(inquiryData);
        }

        private void OnHeroSelected(List<InquiryElement> selection, List<Hero> heroes)
        {
            if (selection.Count == 0)
                return;

            var id = (string)selection[0].Identifier;
            var chosenHero = heroes.FirstOrDefault(x => x.StringId == id);

            if (chosenHero == null)
                return;

            if (PlayerEncounter.Current != null)
            {
                PlayerEncounter.LeaveEncounter = true;
            }

            CampaignMapConversation.OpenConversation(
                new ConversationCharacterData(CharacterObject.PlayerCharacter),
                new ConversationCharacterData(chosenHero.CharacterObject)
            );
        }
    }
}