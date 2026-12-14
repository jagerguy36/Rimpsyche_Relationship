using HarmonyLib;
using RimWorld;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(Pawn_RelationshipTracker), nameof(Pawn_RelationshipTracker.DissolveCasualRelation))]
    public static class Pawn_RelationshipTracker_DissolveCasualRelation_Patch
    {
        public static void Postfix(Pawn_RelationshipTracker __instance, DirectPawnRelation rel, bool wentNowhere)
        {
            if (wentNowhere) RPR_Utility.NotifyCasual(__instance.pawn, rel.otherPawn, "RPR_WentNowhere", "RPR_LetterLabelWentNowhere", false);
            else RPR_Utility.NotifyCasual(__instance.pawn, rel.otherPawn, "RPR_DriftedApart", "RPR_LetterLabelDriftedApart", false);
        }
    }
}
