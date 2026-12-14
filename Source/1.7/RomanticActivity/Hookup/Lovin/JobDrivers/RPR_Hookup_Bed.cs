using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_BedLovin : RPR_Hookup_SexBase
    {
        private Building_Bed Bed => (Building_Bed)(Thing)job.GetTarget(AdditionalInd);

        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            if (!base.TryMakeActivityReservations(errorOnFailed)) return false;
            if (pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed))
            {
                return pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed);
            }
            return false;
        }
        protected override void SetupConditions()
        {
            this.FailOnDespawnedOrNull(AdditionalInd);
            this.FailOnForbidden(AdditionalInd);
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return MakeGatherToil(LocationCell, reserve: false);
            yield return MakeMillAroundToil(LocationCell);
            yield return Toils_Goto.GotoCell(LocationCell, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(IntVec3.Invalid);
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
                if (isInitiator)
                {
                    Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                    PsychicBonidng(pawn, Partner);
                }
            };
            lovin.tickIntervalAction = delegate (int delta)
            {
                if (pawn.IsHashIntervalTick(100, delta))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
                pawn.GainComfortFromCellIfPossible(delta);
            };
            AddLovinToilOutcome(lovin, PartnerInd);
            lovin.socialMode = RandomSocialMode.Off;
            yield return lovin;
        }
    }

}

