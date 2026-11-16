using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
using WanderersInParties.Core;

namespace WanderersInParties.Patches;

// WIP-FEATURE: Player companion limit (base + per clan tier) | gate: setting:EnableCompanions | Postfix: keeps vanilla's perk bonus on top of the new base
[HarmonyPatch(typeof(DefaultClanTierModel), nameof(DefaultClanTierModel.GetCompanionLimit))]
internal static class DefaultClanTierModelPatch
{
    private static void Postfix(Clan clan, ref int __result)
    {
        if (!ModSettings.EnableCompanions) return;

        int vanillaBase = clan.Tier + Balance.CompanionLimit.VanillaBaseLimit;

        int perkBonus = __result - vanillaBase;

        int newBase = vanillaBase;
        int maxCompanions = ModSettings.MaxCompanions;
        if (maxCompanions >= 0)
            newBase = maxCompanions;
        int maxCompanionsTier = ModSettings.MaxCompanionsTier;
        if (maxCompanionsTier >= 0)
            newBase += clan.Tier * maxCompanionsTier;

        if (newBase == 0) __result = newBase;
        else __result = newBase + perkBonus;
    }
}
