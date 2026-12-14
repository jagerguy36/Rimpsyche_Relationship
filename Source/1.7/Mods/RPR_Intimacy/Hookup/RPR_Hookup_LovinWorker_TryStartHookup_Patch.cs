using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(RPR_Hookup_LovinWorker), nameof(RPR_Hookup_LovinWorker.TryStartHookup))]
    public static class RPR_Hookup_LovinWorker_TryStartHookup_Patch
    {
        public static bool Prefix(ref bool __result, Pawn a, Pawn b, bool continued)
        {
            IntVec3 lovinSpot = SexUtilities.FindLovinSpot(a, b);
            Job jobA = JobMaker.MakeJob(IntimacyJobDefOf.SEX_SexLead, b, lovinSpot);
            Job jobB = JobMaker.MakeJob(IntimacyJobDefOf.SEX_Sex, a, lovinSpot);
            a.jobs.StartJob(jobA, continued ? JobCondition.Succeeded : JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            b.jobs.StartJob(jobB, continued ? JobCondition.Succeeded : JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            __result = true;
            return false;
        }
    }
}
