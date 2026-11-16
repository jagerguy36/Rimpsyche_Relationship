using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    //If either one of the pawn is joined then run the JoinInBedLovin instead
    [HarmonyPatch(typeof(JobGiver_DoLovin), "TryGiveJob")]
    public static class JobGiver_DoLovin_TryGiveJob_Patch
    {
        public static void Postfix(ref Job __result, Pawn pawn)
        {
            if (__result == null) return;
            Pawn partner = __result.targetA.Pawn;
            if (pawn.CurJob?.def != DefOfRPR.RPR_JoinInBed && partner?.CurJob?.def != DefOfRPR.RPR_JoinInBed) return;
            __result = RPR_BedJoiningUtility.JoinedLovinJob(__result);
        }
    }
}
