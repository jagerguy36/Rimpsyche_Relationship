using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_MakeoutWorker : RPR_MakeoutWorker
    {
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient)
        {
            if (TryStartHookup(initiator, recipient)) return true;
            return false;
        }
        private static readonly List<(RPR_SeatedDateKind kind, float weight)> candidates = new(3);
        public static bool TryStartHookup(Pawn a, Pawn b, bool inheritLord = false)
        {
            IntVec3 position = MakeoutUtility.FindHookupLocation(a, b, out Building_Bed bed, out int pawnSpot, out int partnerSpot);
            if (!position.IsValid) return false;
            return TryStartDateOfKind(a, b, position, bed, pawnSpot, partnerSpot, inheritLord);
        }
        private static bool TryStartDateOfKind(Pawn a, Pawn b, IntVec3 position, Building_Bed bed, int pawnSpot, int partnerSpot, bool inheritLord)
        {
            //Choose Hookup Kind
            string activityName = "Makeout";
            JobDef jobDef = DefOfRPR.RPR_Necking;
            if (RPR_LovinUtility.IdeoAllowsLovin(a, b))
            {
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
            }

            //Build LordJob
            if (inheritLord && a.lord.LordJob is RPR_HangoutLord existingLordJob)
            {
                existingLordJob.OwnedJob = jobDef;
            }
            else
            {
                var lordJob = new RPR_Hookup_MakeoutLord(a, b, jobDef, activityName);
                Lord lord = LordMaker.MakeNewLord(a.Faction, lordJob, a.Map, new List<Pawn> { a, b });
                if (lord == null) return false;
                lord.CurLordToil?.UpdateAllDuties();
            }
            Job jobA;
            Job jobB;
            if (bed != null)
            {
                jobA = JobMaker.MakeJob(jobDef, b, bed, bed.GetSleepingSlotPos(pawnSpot));
                jobB = JobMaker.MakeJob(jobDef, a, bed, bed.GetSleepingSlotPos(partnerSpot));
            }
            else
            {
                jobA = JobMaker.MakeJob(jobDef, b, position);
                jobB = JobMaker.MakeJob(jobDef, a, position);
            }

            // Recipient first — TryExecute runs inside the initiator's interaction tick.
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            return true;
        }
    }
}