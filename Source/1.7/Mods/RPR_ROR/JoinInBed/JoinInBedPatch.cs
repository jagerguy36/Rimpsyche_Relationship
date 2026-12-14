using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.ROR
{

    [HarmonyPatch(typeof(RPR_BedJoiningUtility), nameof(RPR_BedJoiningUtility.WantsToJoinInBed))]
    public static class ROR_RPR_BedJoiningUtility_WantsToJoinInBed_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn, ref bool sleepOnly)
        {
            if (__result) return;
            if (pawn.HasActiveRomanceNeed(out var need) && need.CurCategory < RomanceDesireCategory.Intermediate)
            {
                __result = true;
                sleepOnly = true; //__result was false: no sex
            }
        }
    }
    [HarmonyPatch(typeof(RPR_JobGiver_GetRestJoinPartner), nameof(RPR_JobGiver_GetRestJoinPartner.TryGiveJoinInBedJob))]
    public static class ROR_RPR_JobGiver_GetRestJoinPartner_TryGiveJoinInBedJob_Patch
    {
        public static void Postfix(ref Job __result, Building_Bed bed, Pawn pawn)
        {
            if (__result != null) return;
            if (pawn.HasActiveRomanceNeed(out var need) && need.CurCategory < RomanceDesireCategory.Intermediate)
            {
                __result = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, bed); //Partner declined lovin: sleep beside them
            }
        }
    }
}
