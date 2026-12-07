using BetterRomance;
using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    //WBR swaps age curve for its own.
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.GenerateRandomMinTicksToNextLovin))]
    public static class RPR_LovinUtility_GenerateRandomMinTicksToNextLovin_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var curveField = AccessTools.Field(typeof(JobDriver_Lovin), "LovinIntervalHoursFromAgeCurve");
            bool patched = false;
            foreach (CodeInstruction code in instructions)
            {
                if (code.LoadsField(curveField))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code); // pawn (static method, so argument 0)
                    yield return CodeInstruction.Call(typeof(SettingsUtilities), nameof(SettingsUtilities.GetLovinCurve));
                    patched = true;
                    continue;
                }
                yield return code;
            }
            if (!patched) Log.Error("[Rimpsyche - Relationship] RPR_LovinUtility.GenerateRandomMinTicksToNextLovin: no age curve found. WBR's lovin curve not applied.");
        }
    }
}
