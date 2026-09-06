using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_BedLovin : RPR_MakeoutJobDriver
    {
        private const TargetIndex PartnerInd = TargetIndex.A;
        private const TargetIndex BedInd = TargetIndex.B;
        private const TargetIndex PositionInd = TargetIndex.C;
        private Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        private Thing Bed => job.GetTarget(BedInd).Thing;
        private IntVec3 Position => job.GetTarget(PositionInd).Cell;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Necking for {pawn.LabelShort}. JobDef : {job.def.defName}");
            return pawn.Reserve(Partner, job, errorOnFailed: errorOnFailed);
            //return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnForbidden(BedInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return Toils_Reserve.Reserve(BedInd, 2, 0);
            yield return MakeGatherToil(Position, false);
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
            lovin.initAction = delegate
            {
                FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                //Nude Condition
                //if (pawn.GetLord()?.LordJob is RPR_MakeoutLord makeoutLord)
                //    makeoutLord.drawNude = true;
            };
            lovin.defaultCompleteMode = ToilCompleteMode.Never;
            lovin.tickAction = delegate
            {
                if (pawn.IsHashIntervalTick(100))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            };
            layDown.tickIntervalAction = delegate (int delta)
            {
                pawn.GainComfortFromCellIfPossible(delta);
            };
            yield return lovin;
        }
    }

}

