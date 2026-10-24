using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(ThoughtWorker_Affair), "CurrentSocialStateInternal")]
    public static class ThoughtWorker_Affair_CurrentSocialStateInternal_Patch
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
                    yield return new CodeInstruction(OpCodes.Ldloc_1);
                    yield return new CodeInstruction(OpCodes.Ldloc_2);
                    yield return new CodeInstruction(OpCodes.Callvirt,AccessTools.Method(typeof(List<DirectPawnRelation>),"get_Item"));
                    yield return new CodeInstruction(OpCodes.Ldfld,AccessTools.Field(typeof(DirectPawnRelation), nameof(DirectPawnRelation.def)));
                    yield return new CodeInstruction(OpCodes.Ldsfld, loveFriendField);
                    yield return new CodeInstruction(OpCodes.Beq_S, target);
                    injected++;
                    continue;
                }
                yield return codes[i];
            }
            if (injected == 0)
                Log.Error("[Rimpsyche - Relationship] ThoughtWorker_Affair.CurrentSocialStateInternal: no Lover check found. Patch had no effect.");
        }
        // Seeing someone else (stage 1): a committed partner keeps a casual relation while their committed partners already fill the ideology's limit.
        // Casual relations don't take a slot, so this is only when the slots are full. Vanilla's affair (stage 0) wins when both apply.
        public static void Postfix(Pawn p, Pawn otherPawn, ref ThoughtState __result)
        {
            if (__result.Active) return;
            if (!RPR_Utility.LovePartnerRelationExists(p, otherPawn)) return;
            List<DirectPawnRelation> rels = otherPawn.relations.DirectRelations;
            for (int i = 0; i < rels.Count; i++)
            {
                if (rels[i].otherPawn == p || rels[i].otherPawn.Dead) continue;
                if (!RelationshipDatabase.NonCommittedRelationsHash.Contains(rels[i].def)) continue;
                if (!RPR_Utility.HasAvailablePartnerSlot(otherPawn))
                    __result = ThoughtState.ActiveAtStage(1);
                return;
            }
        }
    }
}