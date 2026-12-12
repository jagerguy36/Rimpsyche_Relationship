using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.SuccessChance))]
    public static class InteractionWorker_RomanceAttempt_SuccessChance_Patch
    {
        private static readonly MethodInfo biotechActive = AccessTools.PropertyGetter(typeof(ModsConfig), nameof(ModsConfig.BiotechActive));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool swapped = false;
            foreach (var code in instructions)
            {
                if (!swapped && code.Calls(biotechActive))
                {
                    code.opcode = OpCodes.Ldc_I4_0; // ordered condition always false (always use baseChance)
                    code.operand = null;
                    swapped = true;
                }
                yield return code;
            }
            if (!swapped)
                Log.Error("[Rimpsyche - Relationship] InteractionWorker_RomanceAttempt.SuccessChance: BiotechActive check not found. Patch had no effect.");
        }
    }
}
