using HarmonyLib;
using rjw;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(RPR_Hookup_MakeoutWorker), nameof(RPR_Hookup_MakeoutWorker.TryStartHookup))]
    public static class RPR_Hookup_MakeoutWorker_Patch
    {
        public static bool Prefix(ref bool __result, Pawn a, Pawn b, bool inheritLord)
        {
            Log.Message("Prefixed TryStartHookup called");
            __result = false;
            //Choose Hookup Kind
            string activityName = "Lovin";
            var jobDef = xxx.quick_sex;
            //Build LordJob
            if (inheritLord && a.lord.LordJob is RPR_HangoutLord existingLordJob)
            {
                existingLordJob.OwnedJob = jobDef;
                existingLordJob.shouldCheckDuration = false;
                existingLordJob.ignoreRecipientJob = true;
            }
            else
            {
                var lordJob = new RPR_Hookup_MakeoutLord(a, b, jobDef, activityName);
                lordJob.shouldCheckDuration = false;
                lordJob.ignoreRecipientJob = true;
                lordJob.logInteraction = false;
                Lord lord = LordMaker.MakeNewLord(a.Faction, lordJob, a.Map, new List<Pawn> { a, b });
                if (lord == null) return false;
                lord.CurLordToil?.UpdateAllDuties();
            }
            var jobA = JobMaker.MakeJob(jobDef, b);
            var jobB = JobMaker.MakeJob(DefOfRPR.RPR_GoToPawn, a);
            if (jobA == null || jobB == null) return false;
            // Recipient first — TryExecute runs inside the initiator's interaction tick.
            SexUtility.IncreaseTicksToNextHookup(a);
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            __result = true;
            return false;
        }
    }
}
