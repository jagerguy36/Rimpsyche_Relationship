using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_BedLovin : RPR_Hookup_Sex
    {
        private const TargetIndex PartnerInd = TargetIndex.A;
        private const TargetIndex BedInd = TargetIndex.B;
        private const TargetIndex PositionInd = TargetIndex.C;
        private Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        private Building_Bed Bed => (Building_Bed)(Thing)job.GetTarget(BedInd);
        private IntVec3 Position => job.GetTarget(PositionInd).Cell;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed))
            {
                return pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed);
            }
            return false;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnForbidden(BedInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return MakeGatherToil(Position, reserve:false);
            yield return MakeMillAroundToil(Position);
            yield return Toils_Goto.GotoCell(Position, PathEndMode.OnCell);
            yield return GetReadyAndWait(IntVec3.Invalid);
            //Get in the bed
            Toil layDown = ToilMaker.MakeToil();
            layDown.initAction = delegate
            {
                pawn.pather.StopDead();
                pawn.jobs.curDriver.asleep = false;
                pawn.jobs.posture = PawnPosture.LayingInBed;
            };
            layDown.tickIntervalAction = delegate (int delta)
            {
                pawn.GainComfortFromCellIfPossible(delta);
            };
            yield return layDown;
            Toil lovin = ToilMaker.MakeToil("Lovin");
            lovin.defaultCompleteMode = ToilCompleteMode.Never;
            lovin.initAction = delegate
            {
                if (LordJob.Initiator != pawn) return;
                Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                PsychicBonidng(pawn, Partner);
            };
            lovin.tickIntervalAction = delegate (int delta)
            {
                if (pawn.IsHashIntervalTick(100, delta))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
                pawn.GainComfortFromCellIfPossible(delta);
            };
            AddLovinOutcome(lovin, PartnerInd);
            lovin.socialMode = RandomSocialMode.Off;
            yield return lovin;
        }
    }

}

