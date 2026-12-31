using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using WanderersInParties.Core;

namespace WanderersInParties.Behaviors;

// WIP-FEATURE: A married companion tells you that the partner leaves too, before you dismiss them | gate: the partner is hired by your clan | dialogue line above vanilla's answer to the dismissal
internal class PartnerDialogHandler
{
    private const string DismissalId = "wip_companion_fire_partner";

    internal void RegisterDialogs(CampaignGameStarter game)
    {
        game.AddDialogLine(
            DismissalId,
            VanillaIds.CompanionFireToken,
            VanillaIds.CompanionFireAnswerToken,
            Texts.Ids.PartnerLeavesToo,
            wip_companion_fire_partner_on_condition,
            null,
            Balance.Dialogs.PartnerPriority);
    }

    private static bool wip_companion_fire_partner_on_condition()
    {
        Hero? companion = Hero.OneToOneConversationHero;
        Hero? partner = companion == null ? null : Households.GetHiredPartner(companion);
        if (partner == null) return false;

        MBTextManager.SetTextVariable(Texts.PartnerVariable, partner.Name);
        return true;
    }
}
