using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(CommonChecks), nameof(CommonChecks.IsRomanticPartner))]
    public static class CommonChecks_IsRomanticPartner_Patch
    {
        public static void Postfix(ref bool __result, Pawn asker, Pawn candidate)
        {
            if (__result == false)
            {
                if (asker.relations.DirectRelationExists(DefOfRPR.RPR_Lovefriend, candidate))
                    __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(CommonChecks), nameof(CommonChecks.HasAnyRomanticPartner))]
    public static class CommonChecks_HasAnyRomanticPartner_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn)
        {
            if (__result == false)
            {
                if (pawn.relations.DirectRelations.Exists((DirectPawnRelation rel) => rel.def == DefOfRPR.RPR_Lovefriend))
                    __result = true;
            }
        }
    }

    [HarmonyPatch(typeof(CommonChecks), nameof(CommonChecks.GetRomanticPartners))]
    public static class CommonChecks_GetRomanticPartners_Patch
    {
        //Consider transpiling later
        public static void Postfix(HashSet<Pawn> __result, Pawn pawn)
        {
            if (pawn.relations == null) return;
            var rels = pawn.relations.DirectRelations;
            for (int i = 0; i < rels.Count; i++)
            {
                if (rels[i].def == DefOfRPR.RPR_Lovefriend)
                    __result.Add(rels[i].otherPawn);
            }
        }
    }
}
