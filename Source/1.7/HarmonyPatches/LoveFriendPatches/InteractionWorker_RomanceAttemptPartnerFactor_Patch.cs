using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "PartnerFactor")]
    public static class InteractionWorker_RomanceAttemptPartnerFactor_Patch
    {
        private static Pawn FirstAliveLoveFriend(Pawn recipient)
        {
            return recipient.relations.GetFirstDirectRelationPawn(DefOfRPR.RPR_Lovefriend, x => !x.Dead);
        }
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,ILGenerator il)
        {
            var codes = new List<CodeInstruction>(instructions);
            var fianceField = AccessTools.Field(typeof(PawnRelationDefOf), nameof(PawnRelationDefOf.Fiance));
            bool patched = false;
            for (int i = 0; i < codes.Count; i++)
            {
                yield return codes[i];
                if (!patched && i > 1 && i + 2 < codes.Count && codes[i+2].LoadsField(fianceField)) //ldarg.1
                {
                    var continueLabel = (Label)codes[i - 1].operand;
                    var fianceLabel = il.DefineLabel();
                    yield return CodeInstruction.Call( typeof(InteractionWorker_RomanceAttemptPartnerFactor_Patch), nameof(FirstAliveLoveFriend));
                    yield return new CodeInstruction(OpCodes.Dup);
                    yield return new CodeInstruction(OpCodes.Brfalse_S, fianceLabel);
                    // pawn = FirstAliveLoveFriend(recipient) (duplicated);
                    yield return new CodeInstruction(OpCodes.Stloc_1);


                    // num = 0.65f;
                    yield return new CodeInstruction(OpCodes.Ldc_R4, 0.65f);
                    yield return new CodeInstruction(OpCodes.Stloc_0);

                    yield return new CodeInstruction(OpCodes.Br_S, continueLabel);

                    // Fiance block entry: recreate the original stack.
                    yield return new CodeInstruction(OpCodes.Pop)
                    {
                        labels = new List<Label> { fianceLabel }
                    };
                    yield return new CodeInstruction(OpCodes.Ldarg_1);
                    patched = true;
                }
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] InteractionWorker_RomanceAttempt.PartnerFactor: no Fiance check found. Patch had no effect.");
        }
    }
}