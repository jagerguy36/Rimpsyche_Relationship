using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(JobGiver_GetRest_TryGiveJob_Patch), nameof(JobGiver_GetRest_TryGiveJob_Patch.TryGiveJoinInBedJob))]
    public static class JobGiver_GetRest_TryGiveJoinInBedJob_Patch
    {
        public static bool Prefix(ref Job __result, Building_Bed bed, Pawn partner)
        {
            __result = Rand.Chance(Mathf.Clamp01(RPR_LovinUtility.JoinInBedReceptiveFactor(partner))) ? JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedEntry, partner, bed) : null;
            return false;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.StartJoinInBedSex))]
    public static class RPR_LovinUtility_StartJoinInBedSex_Patch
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
