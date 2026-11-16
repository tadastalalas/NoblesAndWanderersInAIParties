using HarmonyLib;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using WanderersInParties.Core;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Move companions between your parties and garrisons in the clan party screen | gate: setting:CompanionTransfer | Postfix: vanilla blocks hero transfers; allowed for non-leader heroes when the left party belongs to the player clan
[HarmonyPatch(typeof(PartyScreenHelper), nameof(PartyScreenHelper.ClanManageTroopTransferableDelegate))]
internal static class PartyScreenHelperClanManageTroopTransferableDelegatePatch
{
    private static void Postfix(CharacterObject character, PartyScreenLogic.TroopType type,
        PartyScreenLogic.PartyRosterSide side, PartyBase LeftOwnerParty, ref bool __result)
    {
        if (!ModSettings.CompanionTransfer) return;
        if (__result || !character.IsHero) return;
        if (character.HeroObject.IsPartyLeader) return;

        Clan? ownerClan = LeftOwnerParty?.LeaderHero?.Clan ?? LeftOwnerParty?.Owner?.Clan;
        if (ownerClan != Clan.PlayerClan) return;   // garrison Owner = settlement owner's clan leader

        __result = true;
    }
}

// WIP-FEATURE: Move companions between your parties and garrisons in the clan party screen | gate: setting:CompanionTransfer | Postfix: vanilla blocks hero transfers; allowed for non-leader heroes when the left party belongs to the player clan
[HarmonyPatch(typeof(PartyScreenHelper), nameof(PartyScreenHelper.ClanManageTroopAndPrisonerTransferableDelegate))]
internal static class PartyScreenHelperClanManageTroopAndPrisonerTransferableDelegatePatch
{
    private static void Postfix(CharacterObject character, PartyScreenLogic.TroopType type, PartyScreenLogic.PartyRosterSide side, PartyBase LeftOwnerParty, ref bool __result)
    {
        if (!ModSettings.CompanionTransfer) return;
        if (__result) return;
        if (!character.IsHero) return;
        if (character.HeroObject.IsPartyLeader) return;

        Clan? ownerClan = LeftOwnerParty?.LeaderHero?.Clan ?? LeftOwnerParty?.Owner?.Clan;
        if (ownerClan != Clan.PlayerClan) return;

        __result = true;

        if (WipLog.IsDebugEnabled)
            WipLog.Debug($"Transfer for {character.Name} is: {__result}.");
    }
}
