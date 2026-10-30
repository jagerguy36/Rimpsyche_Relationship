using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    //Refugee lodgers who became Sweetheart or Lovebuddy wants to join more. Date+ gets a letter.
    [HarmonyPatchCategory("RPR_RomanceJoinSooner")]
    [HarmonyPatch(typeof(QuestPart_PawnJoinOffer), nameof(QuestPart_PawnJoinOffer.QuestPartTick))]
    public static class QuestPart_PawnJoinOffer_QuestPartTick_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var evaluate = AccessTools.Method(typeof(SimpleCurve), nameof(SimpleCurve.Evaluate), new[] { typeof(float) });
            var pawnField = AccessTools.Field(typeof(QuestPart_PawnJoinOffer), nameof(QuestPart_PawnJoinOffer.pawn));
            bool patched = false;
            foreach (var code in instructions)
            {
                yield return code;
                if (!patched && code.Calls(evaluate))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0);
                    yield return new CodeInstruction(OpCodes.Ldfld, pawnField);
                    yield return CodeInstruction.Call(typeof(QuestPart_PawnJoinOffer_QuestPartTick_Patch), nameof(RomanceJoinMTB));
                    patched = true;
                }
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] QuestPart_PawnJoinOffer.QuestPartTick: no join MTB curve found. Patch had no effect.");
        }
        private static float RomanceJoinMTB(float mtbDays, Pawn pawn)
        {
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                var rel = directRelations[i];
                if (rel.def != DefOfRPR.RPR_Sweetheart && rel.def != DefOfRPR.RPR_Lovebuddy) continue;
                if (!rel.otherPawn.IsColonist || rel.otherPawn.IsQuestLodger()) continue;
                return mtbDays / 2f;
            }
            return mtbDays;
        }
    }
}
