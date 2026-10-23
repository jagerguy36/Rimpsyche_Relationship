using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(Hediff_PsychicLove), nameof(Hediff_PsychicLove.Notify_RelationAdded))]
    public static class Hediff_PsychicLove_Notify_RelationAdded_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            var loverField = AccessTools.Field(typeof(PawnRelationDefOf), nameof(PawnRelationDefOf.Lover));
            var loveFriendField = AccessTools.Field(typeof(DefOfRPR), nameof(DefOfRPR.RPR_Lovefriend));
            int injected = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (i > 0 && Equals(codes[i - 1].operand, loverField) && (codes[i].opcode == OpCodes.Beq_S || codes[i].opcode == OpCodes.Beq))
                {
                    Label target = (Label)codes[i].operand;
                    yield return codes[i];
                    yield return new CodeInstruction(OpCodes.Ldarg_2);
                    yield return new CodeInstruction(OpCodes.Ldsfld, loveFriendField);
                    yield return new CodeInstruction(OpCodes.Beq_S, target);
                    injected++;
                    continue;
                }
                yield return codes[i];
            }
            if (injected == 0)
                Log.Error("[Rimpsyche - Relationship] Hediff_PsychicLove.Notify_RelationAdded: no Lover check found. Patch had no effect.");
        }
    }
}