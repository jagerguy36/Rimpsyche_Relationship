using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_LovinWorker : RPR_HookupWorker
    {
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient)
        {
            return TryStartHookup(initiator, recipient);
        }
        private static readonly List<(RPR_SeatedDateKind kind, float weight)> candidates = new(3);
        public static bool TryStartHookup(Pawn a, Pawn b, bool continued = false)
        {
            IntVec3 position = RPR_HookupUtility.FindHookupLocation(a, b, out Building_Bed bed, out int pawnSpot, out int partnerSpot);
            if (!position.IsValid) return false;
            return TryStartHookupOfKind(a, b, position, bed, pawnSpot, partnerSpot, continued);
        }
        private static bool TryStartHookupOfKind(Pawn a, Pawn b, IntVec3 position, Building_Bed bed, int pawnSpot, int partnerSpot, bool continued)
        {
            //Choose Hookup Kind
            string activityName = "Makeout";
            JobDef jobDef = DefOfRPR.RPR_Necking;
            if (bed != null)
            {
                activityName = "Lovin";
                jobDef = DefOfRPR.RPR_BedLovin;
            }
            else if (RimpsycheRelationshipSettings.EnableHookupNudity)
            {
                activityName = "Lovin";
                jobDef = DefOfRPR.RPR_Quickie;
            }

            Job jobA;
            Job jobB;
            if (bed != null)
            {
                jobA = JobMaker.MakeJob(jobDef, b, bed.GetSleepingSlotPos(pawnSpot), bed);
                jobB = JobMaker.MakeJob(jobDef, a, bed.GetSleepingSlotPos(partnerSpot), bed);
            }
            else
            {
                jobA = JobMaker.MakeJob(jobDef, b, position);
                jobB = JobMaker.MakeJob(jobDef, a, position);
            }

            // Recipient first — TryExecute runs inside the initiator's interaction tick.
            a.jobs.StartJob(jobA, continued ? JobCondition.Succeeded : JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            b.jobs.StartJob(jobB, continued ? JobCondition.Succeeded : JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            if (a.jobs.curDriver is not RPR_HookupDriver aDriver) return false;
            if (b.jobs.curDriver is not RPR_HookupDriver bDriver) return false;
            //aDriver
            aDriver.activityName = activityName;
            aDriver.skipLog = continued;
            aDriver.isInitiator = true;
            //bDriver
            bDriver.activityName = activityName;
            bDriver.skipLog = continued;
            return true;
        }
    }
}