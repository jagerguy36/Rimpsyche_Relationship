using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{

    [HarmonyPatch(typeof(SpouseRelationUtility), nameof(SpouseRelationUtility.GetLoveRelations))]
    public static class SpouseRelationUtility_GetLoveRelations_Patch
    {
        public static void Postfix(Pawn pawn, bool orderByCommitmentLevel, List<DirectPawnRelation> __result)
        {
            if (!orderByCommitmentLevel || __result.Count <= 1) return;

            // Vanilla keys on Spouse/Fiance/Lover only; everything else lands at the
            // tail with no ordering. Refine just that tail by opinion.
            int start = __result.Count;
            while (start > 0 && !IsVanillaRankedTier(__result[start - 1].def)) start--;
            if (__result.Count - start <= 1) return;

            __result.Sort(start, __result.Count - start,
                Comparer<DirectPawnRelation>.Create((x, y) =>
                    pawn.relations.OpinionOf(y.otherPawn).CompareTo(
                    pawn.relations.OpinionOf(x.otherPawn))));
        }

        private static bool IsVanillaRankedTier(PawnRelationDef def) =>
            def == PawnRelationDefOf.Spouse
            || def == PawnRelationDefOf.Fiance
            || def == PawnRelationDefOf.Lover;
    }
}