using HarmonyLib;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.IsLovePartnerRelation))]
    public static class LovePartnerRelationUtility_IsLovePartnerRelation_Patch
    {
        public static void Postfix(PawnRelationDef relation, ref bool __result)
        {
            if (__result) return;
            __result = (relation == DefOfRPR.RPR_Lovefriend);
        }
    }

    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists))]
    public static class LovePartnerRelationUtility_LovePartnerRelationExists_Patch
    {
        public static void Postfix(Pawn first, Pawn second, ref bool __result)
        {
            if (__result) return;
            __result = first.relations.DirectRelationExists(DefOfRPR.RPR_Lovefriend, second);
        }
    }
}