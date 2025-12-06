using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
    public static class InteractionWorker_RomanceAttempt_RandomSelectionWeight_Patch
    {
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            var codes = new List<CodeInstruction>(instructions);
            var inverseLerpMethod = AccessTools.Method(typeof(Mathf), nameof(Mathf.InverseLerp));

            for (int i = 0; i < codes.Count; i++)
            {
                var code = codes[i];
                //Remove * num7 (opinion lerp) so that each interaction can define their own.
                if (i + 4 < codes.Count &&
                    codes[i + 1].opcode == OpCodes.Ldc_R4 && (float)codes[i + 1].operand == 100f &&
                    codes[i + 4].opcode == OpCodes.Call && (MethodInfo)codes[i + 4].operand == inverseLerpMethod)
                {
                    yield return new CodeInstruction(OpCodes.Ldc_R4, 1f);
                    i += 4;
                    continue;
                }

                yield return code;
            }
        }
    }
}
