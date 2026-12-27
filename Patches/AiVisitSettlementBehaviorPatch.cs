using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors.AiBehaviors;
using WanderersInParties.Behaviors;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: A party led by a wanderer hired by an AI clan visits settlements even when the clan has no kingdom | gate: always | Transpiler: for a clan outside a kingdom vanilla's AiHourlyTick skips every party whose leader is no lord, so it would never buy food or recruit. The one IsLord test also accepts hired wanderers; it sits in the middle of a condition, out of reach of a prefix or postfix.
[HarmonyPatch(typeof(AiVisitSettlementBehavior), "AiHourlyTick")]
internal static class AiVisitSettlementBehaviorPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = [.. instructions];
        MethodInfo? isLord = AccessTools.PropertyGetter(typeof(Hero), nameof(Hero.IsLord));
        MethodInfo? replacement = AccessTools.Method(typeof(AiVisitSettlementBehaviorPatch), nameof(IsLordOrHiredWanderer));
        if (isLord == null || replacement == null)
        {
            WipLog.Error("AiVisitSettlementBehavior.AiHourlyTick not patched: Hero.IsLord not found. Parties led by hired wanderers of clans without a kingdom don't visit settlements.");
            return codes;
        }

        int index = -1;
        int found = 0;
        for (int i = 0; i < codes.Count; i++)
        {
            if (!codes[i].Calls(isLord)) continue;
            index = i;
            found++;
        }

        // AiHourlyTick (1.4.8 and 1.5.7) tests IsLord exactly once. Anything else is another game version.
        if (found != 1)
        {
            WipLog.Error($"AiVisitSettlementBehavior.AiHourlyTick not patched: expected one IsLord call, found {found}. Parties led by hired wanderers of clans without a kingdom don't visit settlements.");
            return codes;
        }

        codes[index].opcode = OpCodes.Call;
        codes[index].operand = replacement;
        return codes;
    }

    private static bool IsLordOrHiredWanderer(Hero hero) => hero.IsLord || ClanRules.IsHiredAiWanderer(hero);
}
