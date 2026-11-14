using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    // 1. Float menu label and the social tab romance list.
    [HarmonyPatch(typeof(RelationsUtility), nameof(RelationsUtility.RomanceOption))]
    public static class Patch_RelationsUtility_RomanceOption
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.SuccessChance));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.OrderedFlirtChance));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];

            }
            if (swapped == 0)
                Log.Error($"[Rimpsyche - Relationship] RelationsUtility.RomanceOption: no call to SuccessChance found. Patch had no effect.");
        }
    }
    // 2. Social tab row tooltip.
    [HarmonyPatch(typeof(SocialCardUtility), "RomanceExplanation")]
    public static class Patch_SocialCardUtility_RomanceExplanation
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.SuccessChance));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.OrderedFlirtChance));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];

            }
            if (swapped == 0)
                Log.Error($"[Rimpsyche - Relationship] SocialCardUtility.RomanceExplanation: no call to SuccessChance found. Patch had no effect.");
        }
    }
}
