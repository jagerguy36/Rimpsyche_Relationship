using HarmonyLib;
using rjw;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(RPR_Hookup_LovinWorker), nameof(RPR_Hookup_LovinWorker.TryStartHookup))]
    public static class RPR_Hookup_MakeoutWorker_Patch
    {
        public static bool Prefix(ref bool __result, Pawn a, Pawn b, bool continued)
        {
            Log.Message("Prefixed TryStartHookup called");
            __result = false;
            //Choose Hookup Kind
            var jobDef = xxx.quick_sex;
            //Build LordJob
            var jobA = JobMaker.MakeJob(jobDef, b);
            var jobB = JobMaker.MakeJob(DefOfRPR.RPR_AwaitPawn, a);
            if (jobA == null || jobB == null) return false;
            //!Initiator first! B's waiting job ends at once if A isn't coming for them.
            SexUtility.IncreaseTicksToNextHookup(a);
            a.jobs.StartJob(jobA, continued ? JobCondition.Succeeded : JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            if (a.CurJobDef != jobDef) return false;
            b.jobs.StartJob(jobB, continued ? JobCondition.Succeeded : JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            //B's old job can releas B as it ends. B's Busy is handled by A's job anyway.
            b.compPsyche()?.TryClaimBusy();
            __result = true;
            return false;
        }
    }
}
