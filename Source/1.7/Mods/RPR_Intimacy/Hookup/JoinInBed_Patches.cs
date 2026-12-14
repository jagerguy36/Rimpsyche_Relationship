using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(RPR_JobGiver_GetRestJoinPartner), nameof(RPR_JobGiver_GetRestJoinPartner.TryGiveJoinInBedJob))]
    public static class RPR_JobGiver_GetRestJoinPartner_TryGiveJoinInBedJob_Patch
    {
        public static bool Prefix(ref Job __result, Building_Bed bed, Pawn partner)
        {
            __result = Rand.Chance(Mathf.Clamp01(RPR_BedJoiningUtility.JoinInBedReceptiveFactor(partner))) ? JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedEntry, partner, bed) : null;
            return false;
        }
    }
    [HarmonyPatch(typeof(RPR_BedJoiningUtility), nameof(RPR_BedJoiningUtility.StartJoinInBedSex))]
    public static class RPR_BedJoiningUtility_StartJoinInBedSex_Patch
    {
        public static bool Prefix(ref bool __result, Pawn joiner, Pawn partner, Building_Bed bed)
        {
            IntVec3 lovinSpot = partner.Position;
            partner.jobs.StartJob(JobMaker.MakeJob(IntimacyJobDefOf.SEX_Sex, joiner, lovinSpot), JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            partner.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(JobDefOf.LayDown, bed)); //Intimacy's sex job has no lie-down step: queue the partner's way back to bed.
            joiner.jobs.StartJob(JobMaker.MakeJob(IntimacyJobDefOf.SEX_SexLead, partner, lovinSpot), JobCondition.Succeeded, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            __result = true;
            return false;
        }
    }
}
