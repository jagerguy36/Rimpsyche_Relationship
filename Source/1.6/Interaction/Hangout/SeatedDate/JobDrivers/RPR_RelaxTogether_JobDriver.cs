using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_RelaxTogether_JobDriver : RPR_HangoutJobDriver
    {
        private const TargetIndex TableInd = TargetIndex.A;
        private const TargetIndex ChairInd = TargetIndex.B;
        private Thing Table => job.GetTarget(TableInd).Thing;
        private Thing Chair => job.GetTarget(ChairInd).Thing;
        private IntVec3 tableSurfaceCell = IntVec3.Invalid;
        private IntVec3 chairSeatCell = IntVec3.Invalid;
        private bool ingestStarted = false;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Relax date for {pawn.LabelShort}. JobDef : {job.def.defName}");
            if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(job.GetTarget(TargetIndex.B).Thing, pawn, out var cell))
            {
                cell = job.GetTarget(TargetIndex.B).Cell;
            }
            chairSeatCell = cell;
            tableSurfaceCell = Table.OccupiedRect().ClosestCellTo(cell);
            if (!pawn.ReserveSittableOrSpot(cell, job)) return false;
            Log.Message($"Everything reserved for {pawn.LabelShort} | jobcount: {job.count}");
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.EndOnDespawnedOrNull(TableInd);
            this.EndOnDespawnedOrNull(ChairInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return Toils_General.DoAtomic(delegate
            {
                Log.Message("Toil 1");
            });
            yield return MakeGatherToil(chairSeatCell);
            yield return Toils_General.DoAtomic(delegate
            {
                Log.Message("Toil 2");
            });
            yield return MakeMillAroundToil(chairSeatCell);
            yield return Toils_Goto.GotoCell(chairSeatCell, PathEndMode.OnCell);
            yield return MakeSitDownAndWait(chairSeatCell);
            yield return MakeSocializeToil(IntVec3.Invalid);
            yield return Toils_General.Wait(1);
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref tableSurfaceCell, "tableSurfaceCell", IntVec3.Invalid);
            Scribe_Values.Look(ref chairSeatCell, "chairSeatCell", IntVec3.Invalid);
            Scribe_Values.Look(ref ingestStarted, "ingestStarted", false);
        }
    }

}