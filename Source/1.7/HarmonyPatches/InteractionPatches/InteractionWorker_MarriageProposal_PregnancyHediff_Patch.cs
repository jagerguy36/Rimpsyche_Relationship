using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_MarriageProposal), nameof(InteractionWorker_MarriageProposal.RandomSelectionWeight))]
    public static class InteractionWorker_MarriageProposal_PregnancyHediff_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var hasPregnancy = AccessTools.Method(typeof(HediffSet), nameof(HediffSet.HasPregnancyHediff));
            var hediffSetPawn = AccessTools.Field(typeof(HediffSet), nameof(HediffSet.pawn));
            var isCarryingChildOf = AccessTools.Method(typeof(RPR_Utility), nameof(RPR_Utility.IsCarryingChildOf));
            int swapped = 0;
            foreach (var code in instructions)
            {
                if (!code.Calls(hasPregnancy))
                {
                    yield return code;
                    continue;
                }
                // Vanilla checks the initiator first and then recipient.
                yield return new CodeInstruction(OpCodes.Ldfld, hediffSetPawn).MoveLabelsFrom(code);
                yield return new CodeInstruction(swapped == 0 ? OpCodes.Ldarg_2 : OpCodes.Ldarg_1);
                yield return new CodeInstruction(OpCodes.Call, isCarryingChildOf);
                swapped++;
            }
            if (swapped != 2)
                Log.Error($"[Rimpsyche - Relationship] MarriageProposal.RandomSelectionWeight: expected 2 HasPregnancyHediff calls, found {swapped}.");
        }
    }
}