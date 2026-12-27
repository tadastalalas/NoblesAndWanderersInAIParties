using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.Core;
using WanderersInParties.Behaviors;
using WanderersInParties.Diagnostics;

namespace WanderersInParties.Patches;

// WIP-FEATURE: When a party leader of an AI clan dies, the best lord of the clan in the party takes over, else the best hired wanderer in it | gate: always for lords, setting:WandererPartyLeaders for wanderers | Transpiler: vanilla MakeDead hands the party to the first other hero in its roster, and AI lord parties carry hired wanderers. The one IsHero test of that search becomes WandererLeaders.IsChosenSuccessor, so only the chosen hero takes over, or, with none, the party disbands exactly as vanilla does without another hero. A prefix would have to rebuild MakeDead's leader block and run it before the hero is marked dead.
[HarmonyPatch(typeof(KillCharacterAction), "MakeDead")]
internal static class KillCharacterActionPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> codes = [.. instructions];
        MethodInfo? baseIsHero = AccessTools.PropertyGetter(typeof(BasicCharacterObject), nameof(BasicCharacterObject.IsHero));
        MethodInfo? isHero = AccessTools.PropertyGetter(typeof(CharacterObject), nameof(CharacterObject.IsHero));
        MethodInfo? replacement = AccessTools.Method(typeof(WandererLeaders), nameof(WandererLeaders.IsChosenSuccessor));
        if (baseIsHero == null || isHero == null || replacement == null)
        {
            WipLog.Error("KillCharacterAction.MakeDead not patched: IsHero or WandererLeaders.IsChosenSuccessor not found. A dead leader's party passes to its first other hero.");
            return codes;
        }

        int index = -1;
        int found = 0;
        for (int i = 0; i < codes.Count; i++)
        {
            if (codes[i].Calls(baseIsHero) || codes[i].Calls(isHero))
            {
                index = i;
                found++;
            }
        }

        // MakeDead (1.4.8 and 1.5.7) tests IsHero exactly once: in the search for the new leader. Anything else is another game version.
        if (found != 1)
        {
            WipLog.Error($"KillCharacterAction.MakeDead not patched: expected one IsHero call, found {found}. A dead leader's party passes to its first other hero.");
            return codes;
        }

        codes[index].opcode = OpCodes.Call;
        codes[index].operand = replacement;
        return codes;
    }
}
