using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Library;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

internal class PartyMemberDialogHandler
{
    private const string OtherHeroRootId = "wp_other_hero_root";
    private const string OtherHeroMenuNpcId = "wp_other_hero_menu_npc";
    private const string OtherHeroMenuToken = "wp_other_hero_menu";

    private Hero? _pendingHero;

    internal void OnGameMenuOpened(MenuCallbackArgs args)
    {
        Hero? hero = _pendingHero;
        if (hero == null) return;

        ConversationManager? manager = Campaign.Current?.ConversationManager;
        if (manager == null || manager.IsConversationInProgress) return;

        _pendingHero = null;

        MobileParty party = hero.PartyBelongedTo;
        if (party == null || party != PlayerEncounter.EncounteredMobileParty) return;

        CampaignMapConversation.OpenConversation(
            new ConversationCharacterData(CharacterObject.PlayerCharacter, PartyBase.MainParty),
            new ConversationCharacterData(hero.CharacterObject, party.Party));
    }

    internal void RegisterDialogs(CampaignGameStarter game)
    {
        AddPartyMemberRootDialog(game);
        AddPartyMemberPrompt(game);
    }

    private void AddPartyMemberRootDialog(CampaignGameStarter game)
    {
        game.AddPlayerLine(
            OtherHeroRootId,
            VanillaIds.HeroMainOptionsToken,
            OtherHeroMenuToken,
            Texts.Ids.OtherHeroRoot,
            CanSpeakWithPartyMember,
            ShowPartyMemberSelection,
            Balance.Dialogs.DefaultPriority,
            null,
            null
        );
    }

    private bool CanSpeakWithPartyMember()
    {
        if (PlayerEncounter.EncounteredMobileParty == null)
            return false;

        Hero hero = Hero.OneToOneConversationHero;

        if (hero == null)
            return false;

        MobileParty party = hero.PartyBelongedTo;

        if (party == null || party == MobileParty.MainParty)
            return false;

        if (party.MemberRoster.TotalHeroes <= 1)
            return false;

        return true;
    }

    private void AddPartyMemberPrompt(CampaignGameStarter game)
    {
        game.AddDialogLine(
            OtherHeroMenuNpcId,
            OtherHeroMenuToken,
            VanillaIds.HeroMainOptionsToken,
            Texts.Ids.OtherHeroMenuNpc,
            null,
            null,
            Balance.Dialogs.DefaultPriority,
            null
        );
    }

    private void ShowPartyMemberSelection()
    {
        Hero speaker = Hero.OneToOneConversationHero;

        if (speaker == null)
            return;

        MobileParty party = speaker.PartyBelongedTo;

        if (party == null)
            return;

        List<Hero> heroes = party.MemberRoster.GetTroopRoster()
            .Where(h => h.Character.IsHero && h.Character.HeroObject != speaker)
            .Select(h => h.Character.HeroObject)
            .ToList();

        ShowHeroSelectionInquiry(heroes);
    }

    private void ShowHeroSelectionInquiry(List<Hero> heroes)
    {
        List<InquiryElement> elements = heroes.Select(h => new InquiryElement(
            h.StringId,
            h.Name.ToString(),
            new CharacterImageIdentifier(CharacterCode.CreateFrom(h.CharacterObject)),
            true,
            ""
        )).ToList();

        MultiSelectionInquiryData inquiryData = new(
            "",
            "",
            elements,
            true,
            1,
            1,
            GameTexts.FindText(VanillaIds.OkText).ToString(),
            GameTexts.FindText(VanillaIds.CancelText).ToString(),
            list => OnHeroSelected(list, heroes),
            _ => { }
        );

        MBInformationManager.ShowMultiSelectionInquiry(inquiryData);
    }

    private void OnHeroSelected(List<InquiryElement> selection, List<Hero> heroes)
    {
        if (selection == null || selection.Count == 0) return;

        string id = (string)selection[0].Identifier;
        Hero? chosenHero = heroes.FirstOrDefault(x => x.StringId == id);
        ConversationManager? manager = Campaign.Current?.ConversationManager;
        if (chosenHero?.CharacterObject == null || chosenHero.PartyBelongedTo == null || manager == null) return;

        // Opening a new conversation inside ConversationEndOneShot stacks it on the still-live
        // conversation mission/tableau (null SpeakerAgent crash). Defer to OnTick instead.
        _pendingHero = chosenHero;
        manager.EndConversation();
    }
}
