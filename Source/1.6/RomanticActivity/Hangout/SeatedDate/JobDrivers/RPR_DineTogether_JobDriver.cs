using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_DineTogether_JobDriver : RPR_SeatedDate_JobDriver
    {
        protected Thing IngestibleSource => job.GetTarget(AdditionalInd).Thing;
        // Scribed
        private bool ingestStarted = false;
        protected IntVec3 tableSurfaceCell = IntVec3.Invalid;
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            if (!base.TryMakeActivityReservations(errorOnFailed)) return false;
            if (!pawn.Reserve(IngestibleSource, job, 10, job.count, null, errorOnFailed)) return false;
            return true;
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return Toils_Goto.GotoThing(AdditionalInd, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(AdditionalInd);
            yield return Toils_Haul.StartCarryThing(AdditionalInd).FailOnDestroyedNullOrForbidden(AdditionalInd);
            yield return MakeGatherToil(ChairSeatCell);
            yield return MakeMillAroundToil(ChairSeatCell);
            yield return Toils_Goto.GotoCell(ChairSeatCell, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(ChairSeatCell);
            yield return Toils_General.DoAtomic(delegate
            {
                tableSurfaceCell = table.OccupiedRect().ClosestCellTo(ChairSeatCell);
                ingestStarted = true;
            });
            yield return MakeInitChatIntervalToil();
            yield return ChewIngestibleOnDate(pawn, AdditionalInd, tableSurfaceCell)
                .FailOn((Toil x) => !IngestibleSource.Spawned && (pawn.carryTracker == null || pawn.carryTracker.CarriedThing != IngestibleSource))
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_Ingest.FinalizeIngest(pawn, AdditionalInd);
            yield return MakeSocializeToil(IntVec3.Invalid);
        }
        public override bool ModifyCarriedThingDrawPos(ref Vector3 drawPos, ref bool flip)
        {
            if (!ingestStarted) return false;
            return JobDriver_Ingest.ModifyCarriedThingDrawPosWorker(ref drawPos, ref flip, tableSurfaceCell, pawn);
        }

        private const int IngestToilTick = 1000;
        protected Toil ChewIngestibleOnDate(Pawn chewer, TargetIndex ingestibleInd, IntVec3 earSurfaceCell)
        {
            Toil toil = ToilMaker.MakeToil("ChewIngestible");
            toil.socialMode = RandomSocialMode.Off;
            toil.initAction = delegate
            {
                Log.Message($"ChewIngestible started for {chewer}");
                Thing thing = toil.actor.CurJob.GetTarget(ingestibleInd).Thing;
                Pawn actor = toil.actor;
                if (!thing.IngestibleNow)
                {
                    chewer.jobs.EndCurrentJob(JobCondition.Incompletable);
                }
                else
                {
                    toil.actor.pather.StopDead();
                    actor.jobs.curDriver.ticksLeftThisToil = IngestToilTick;
                    if (thing.Spawned)
                    {
                        thing.Map.physicalInteractionReservationManager.Reserve(chewer, actor.CurJob, thing);
                    }
                }
            };
            toil.tickIntervalAction = delegate (int delta)
            {
                Thing thing = toil.actor.CurJob.GetTarget(ingestibleInd).Thing;
                if (thing != null && thing.Spawned)
                {
                    toil.actor.rotationTracker.FaceCell(thing.Position);
                }
                else if (earSurfaceCell.IsValid)
                {
                    toil.actor.rotationTracker.FaceCell(earSurfaceCell);
                }
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                {
                    Log.Message($"{pawn.LabelShort} called MTB with chatIntervalTicks: {chatIntervalTicks}");
                    pawn.interactions.TryInteractWith(Partner, DefOfRimpsyche.Rimpsyche_StartConversation);
                }
                toil.actor.GainComfortFromCellIfPossible(delta);
            };
            toil.WithProgressBar(ingestibleInd, delegate
            {
                Thing thing = toil.actor.CurJob.GetTarget(ingestibleInd).Thing;
                return (thing == null) ? 1f : (1f - (float)toil.actor.jobs.curDriver.ticksLeftThisToil / IngestToilTick);
            });
            toil.defaultCompleteMode = ToilCompleteMode.Delay;
            toil.FailOnDestroyedOrNull(ingestibleInd);
            toil.AddFinishAction(delegate
            {
                Thing thing = chewer?.CurJob?.GetTarget(ingestibleInd).Thing;
                if (thing != null && chewer.Map.physicalInteractionReservationManager.IsReservedBy(chewer, thing))
                {
                    chewer.Map.physicalInteractionReservationManager.Release(chewer, toil.actor.CurJob, thing);
                }
            });
            toil.handlingFacing = true;
            //Toils_Ingest.AddIngestionEffects(toil, chewer, ingestibleInd, eatSurfaceInd);
            return toil;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ingestStarted, "ingestStarted", false);
            Scribe_Values.Look(ref tableSurfaceCell, "tableSurfaceCell", IntVec3.Invalid);
        }
    }
}
