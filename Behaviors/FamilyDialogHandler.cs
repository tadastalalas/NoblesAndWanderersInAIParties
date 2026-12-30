using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

internal class FamilyDialogHandler
{
    private const string FamilyRootId = "wp_family_root";
    private const string FamilyMenuNpcId = "wp_family_menu_npc";
    private const string FamilyAsParentId = "wp_family_as_parent";
    private const string FamilyAsSiblingId = "wp_family_as_sibling";
    private const string FamilyAsChildId = "wp_family_as_child";
    private const string FamilyCancelId = "wp_family_cancel";
    private const string FamilyConfirmId = "wp_family_confirm";
    private const string FamilyMenuToken = "wp_family_menu";
    private const string FamilyConfirmToken = "wp_family_confirm";

    private const string RoleNone = "none";
    private const string RoleParent = "parent";
    private const string RoleSibling = "sibling";
    private const string RoleChild = "child";

    private string _selectedFamilyRole = RoleNone;

    internal void RegisterDialogs(CampaignGameStarter game)
    {
        if (!ModSettings.EnableMakeFamilyDialogues)
            return;

        AddFamilyRootDialog(game);
        AddFamilyMenuPrompt(game);
        AddFamilyRoleOptions(game);
        AddFamilyConfirmation(game);
    }

    private void AddFamilyRootDialog(CampaignGameStarter game)
    {
        game.AddPlayerLine(
            FamilyRootId,
            VanillaIds.HeroMainOptionsToken,
            FamilyMenuToken,
            Texts.Ids.FamilyRoot,
            CanStartFamilyDialog,
            null,
            Balance.Dialogs.DefaultPriority,
            null,
            null
        );
    }

    private bool CanStartFamilyDialog()
    {
        Hero hero = Hero.OneToOneConversationHero;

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
            FamilyMenuNpcId,
            FamilyMenuToken,
            FamilyMenuToken,
            Texts.Ids.FamilyMenuNpc,
            null,
            null,
            Balance.Dialogs.DefaultPriority,
            null
        );
    }

    private void AddFamilyRoleOptions(CampaignGameStarter game)
    {
        // Parent option
        game.AddPlayerLine(
            FamilyAsParentId,
            FamilyMenuToken,
            FamilyConfirmToken,
            Texts.Ids.FamilyAsParent,
            null,
            () => _selectedFamilyRole = RoleParent,
            Balance.Dialogs.FamilyAsParentPriority,
            null,
            null
        );

        // Sibling option
        game.AddPlayerLine(
            FamilyAsSiblingId,
            FamilyMenuToken,
            FamilyConfirmToken,
            Texts.Ids.FamilyAsSibling,
            null,
            () => _selectedFamilyRole = RoleSibling,
            Balance.Dialogs.FamilyAsSiblingPriority,
            CanAddAsSibling,
            null
        );

        // Child option
        game.AddPlayerLine(
            FamilyAsChildId,
            FamilyMenuToken,
            FamilyConfirmToken,
            Texts.Ids.FamilyAsChild,
            null,
            () => _selectedFamilyRole = RoleChild,
            Balance.Dialogs.FamilyAsChildPriority,
            null,
            null
        );

        // Cancel option
        game.AddPlayerLine(
            FamilyCancelId,
            FamilyMenuToken,
            VanillaIds.LordPretalkToken,
            Texts.Ids.FamilyCancel,
            null,
            null,
            Balance.Dialogs.FamilyCancelPriority,
            null,
            null
        );
    }

    private bool CanAddAsSibling(out TextObject explanation)
    {
        explanation = TextObject.GetEmpty();

        Hero hero = Hero.OneToOneConversationHero;
        Hero mainHero = Hero.MainHero;

        bool hasNoParents = mainHero.Father == null
            && mainHero.Mother == null
            && hero.Father == null
            && hero.Mother == null;

        if (hasNoParents)
        {
            explanation = new TextObject(Texts.Ids.FamilySiblingError);
            return false;
        }

        return true;
    }

    private void AddFamilyConfirmation(CampaignGameStarter game)
    {
        game.AddDialogLine(
            FamilyConfirmId,
            FamilyConfirmToken,
            VanillaIds.LordPretalkToken,
            Texts.Ids.FamilyConfirm,
            null,
            OnFamilyConfirmed,
            Balance.Dialogs.DefaultPriority,
            null
        );
    }

    private void OnFamilyConfirmed()
    {
        Hero npc = Hero.OneToOneConversationHero;

        if (npc == null)
            return;

        if (AssignFamilyRole(npc, _selectedFamilyRole))
            PromoteToNoble(npc);

        _selectedFamilyRole = RoleNone;
    }

    private bool AssignFamilyRole(Hero npc, string role)
    {
        switch (role)
        {
            case RoleParent: AssignAsParent(npc); return true;
            case RoleSibling: return TryAssignAsSibling(npc);
            case RoleChild: AssignAsChild(npc); return true;
            default: return false;
        }
    }

    private void AssignAsParent(Hero npc)
    {
        if (npc.IsFemale)
            Hero.MainHero.Mother = npc;
        else
            Hero.MainHero.Father = npc;
    }

    private bool TryAssignAsSibling(Hero npc)
    {
        if (Hero.MainHero.Father == null && Hero.MainHero.Mother == null
                                         && npc.Father == null && npc.Mother == null)
        {
            InformationManager.DisplayMessage(new InformationMessage(
                new TextObject(Texts.Ids.FamilySiblingError).ToString()));
            return false;
        }

        if (Hero.MainHero.Father != null) npc.Father = Hero.MainHero.Father;
        else if (npc.Father != null) Hero.MainHero.Father = npc.Father;

        if (Hero.MainHero.Mother != null) npc.Mother = Hero.MainHero.Mother;
        else if (npc.Mother != null) Hero.MainHero.Mother = npc.Mother;

        return true;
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

        if (ModSettings.ChangeName)
        {
            npc.SetName(npc.FirstName, npc.FirstName);
        }

        npc.Clan = Clan.PlayerClan;

        if (npc.Occupation != Occupation.Lord)
        {
            npc.SetNewOccupation(Occupation.Lord);
        }

        WanderersInPartiesBehavior.Instance?.Contracts.EndRelease(npc, ReleaseEndReasons.BecameLord);
        ServiceNotices.Raise(NoticeKinds.Promoted, npc, Clan.PlayerClan, PromotionReasons.Family);
    }
}
