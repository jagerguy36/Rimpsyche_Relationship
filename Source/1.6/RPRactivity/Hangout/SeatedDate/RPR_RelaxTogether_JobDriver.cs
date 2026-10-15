using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_RelaxTogether_JobDriver : RPR_BaseRelationJobDriver
    {
        private const TargetIndex TableInd = TargetIndex.B;
        private const TargetIndex ChairInd = TargetIndex.C;
        private Thing Table => job.GetTarget(TableInd).Thing;
        private Thing Chair => job.GetTarget(ChairInd).Thing;
        private IntVec3 tableSurfaceCell = IntVec3.Invalid;
        private IntVec3 chairSeatCell = IntVec3.Invalid;

        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Relax date for {pawn.LabelShort}. JobDef : {job.def.defName}");
            if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(job.GetTarget(TargetIndex.C).Thing, pawn, out var cell))
            {
                cell = job.GetTarget(TargetIndex.C).Cell;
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
            yield return MakeGatherToil(chairSeatCell);
            yield return MakeMillAroundToil(chairSeatCell);
            yield return Toils_Goto.GotoCell(chairSeatCell, PathEndMode.OnCell);
            yield return GetReadyAndWait(chairSeatCell);
            yield return MakeSocializeToil(IntVec3.Invalid);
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
