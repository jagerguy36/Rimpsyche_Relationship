using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "BreakLoverAndFianceRelations")]
    [HarmonyBefore("rimworld.divineDerivative.romance")] //WBR prefix skips the original.
    public static class BreakLoverAndFianceRelations_Patch
    {
        public static void Prefix(Pawn pawn, out List<Pawn> __state)
        {
            __state = null;
            for (int guard = 200; guard > 0; guard--)
            {
                if (new HistoryEvent(pawn.GetHistoryEventForLoveRelationCountPlusOne(), pawn.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                    return;

                Pawn partner = LovePartnerRelationUtility.ExistingLeastLikedPawnWithRelation(pawn, (DirectPawnRelation r) => r.def == DefOfRPR.RPR_Lovefriend);
                if (partner == null) return;

                pawn.relations.RemoveDirectRelation(DefOfRPR.RPR_Lovefriend, partner);
                pawn.relations.AddDirectRelation(PawnRelationDefOf.ExLover, partner);

                if (__state == null) __state = new List<Pawn>();
                __state.Add(partner);
            }
        }

        public static void Postfix(Pawn pawn, ref List<Pawn> oldLoversAndFiances, List<Pawn> __state)
        {
            // Only spouses are left and the new partner goes over the limit: vanilla's affair (-70) takes over, so the sex outside the relationship memory folds into it.
            // Not with WBR. WBR cheated on thought is meant to stack with the affair.
            if (!RimpsycheRelationship.WBRLoaded && !RPR_Utility.HasAvailablePartnerSlot(pawn))
            {
                List<DirectPawnRelation> rels = pawn.relations.DirectRelations;
                for (int i = 0; i < rels.Count; i++)
                {
                    if (rels[i].def == PawnRelationDefOf.Spouse && !rels[i].otherPawn.Dead)
                        rels[i].otherPawn.needs?.mood?.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(ThoughtDefOf.CheatedOnMe, pawn);
                }
            }
            if (__state != null)
            {
                if (oldLoversAndFiances != null) __state.AddRange(oldLoversAndFiances);
                oldLoversAndFiances = __state;
            }
            if (oldLoversAndFiances == null) return;
            for (int i = 0; i < oldLoversAndFiances.Count; i++)
            {
                Pawn ex = oldLoversAndFiances[i];
                pawn.compPsyche()?.Sexuality.ClampRelationshipWith(ex, 0.05f);
                ex.compPsyche()?.Sexuality.ClampRelationshipWith(pawn, 0.05f);
            }
        }
    }
}