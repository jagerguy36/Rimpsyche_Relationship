using HarmonyLib;
using RimWorld;
using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(AfterSexUtility), nameof(AfterSexUtility.FinalizeThought))]
    public static class AfterSexUtility_FinalizeThought_Patch
    {
        public static void Postfix(ThoughtDef thoughtgain, Pawn pawn, Pawn partner, SexProps props)
        {
            //Consensual, non core lovin for humanlikes. Called once per pawn.
            if (thoughtgain != ThoughtDefOf.GotSomeLovin) return;
            if (props.isWhoring) return;
            RPR_Utility.ApplyCheating(pawn, partner);
            //Condition to make it run only once per act.
            if (pawn == props.pawn) RPR_Utility.PromoteAfterHookup(pawn, partner); //Checks both psyches itself.
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche == null) return;
            //Promotion reads the previous lovin, so record this one after.
            pawnPsyche.Relationship.Notify_LovinWith(partner);
            //Takes over from Sexuality.
            if (pawnPsyche.Enabled) pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
        }
    }
}
