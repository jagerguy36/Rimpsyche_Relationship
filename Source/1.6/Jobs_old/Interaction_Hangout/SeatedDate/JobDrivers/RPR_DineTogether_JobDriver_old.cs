using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_DineTogether_JobDriver_old : RPR_HangoutJobDriver
    {
        private const TargetIndex TableInd = TargetIndex.A;
        private const TargetIndex ChairInd = TargetIndex.B;
        private const TargetIndex IngestibleInd = TargetIndex.C;
        private Thing Table => job.GetTarget(TableInd).Thing;
        private Thing Chair => job.GetTarget(ChairInd).Thing;
        private Thing IngestibleSource => job.GetTarget(IngestibleInd).Thing;
        private IntVec3 tableSurfaceCell = IntVec3.Invalid;
        private IntVec3 chairSeatCell = IntVec3.Invalid;
        private bool dineStarted = false;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Dine date for {GetActor().LabelShort}. JobDef : {job.def.defName}");
            if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(job.GetTarget(TargetIndex.B).Thing, pawn, out var cell))
            {
                cell = job.GetTarget(TargetIndex.B).Cell;
            }
            chairSeatCell = cell;
            tableSurfaceCell = Table.OccupiedRect().ClosestCellTo(cell);
            if (!pawn.ReserveSittableOrSpot(cell, job)) return false;
            if (!pawn.Reserve(IngestibleSource, job, 10, job.count, null, errorOnFailed)) return false;
            Log.Message($"Everything reserved for {GetActor().LabelShort} | jobcount: {job.count}");
            return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.EndOnDespawnedOrNull(TableInd);
            this.EndOnDespawnedOrNull(ChairInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return Toils_Goto.GotoThing(IngestibleInd, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(IngestibleInd);
            yield return Toils_Haul.StartCarryThing(IngestibleInd).FailOnDestroyedNullOrForbidden(IngestibleInd);
            yield return MakeGatherToil(chairSeatCell);
            yield return MakeMillAroundToil(chairSeatCell);
            yield return Toils_Goto.GotoCell(chairSeatCell, PathEndMode.OnCell);
            yield return GetReadyAndWait(chairSeatCell);
            yield return Toils_General.DoAtomic(delegate
            {
                dineStarted = true;
            });
            yield return ChewIngestibleOnDate(pawn, IngestibleInd, tableSurfaceCell)
                .FailOn((Toil x) => !IngestibleSource.Spawned && (pawn.carryTracker == null || pawn.carryTracker.CarriedThing != IngestibleSource))
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_Ingest.FinalizeIngest(pawn, IngestibleInd);
            yield return MakeSocializeToil(IntVec3.Invalid);
        }

        public override bool ModifyCarriedThingDrawPos(ref Vector3 drawPos, ref bool flip)
        {
            if (!dineStarted) return false;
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
                var compPsyche = pawn.compPsyche();
                if (compPsyche?.Enabled == true)
                    chatIntervalTicks = BaseChatIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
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
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || partner.Dead || !partner.Spawned)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                {
                    Log.Message($"{pawn.LabelShort} called MTB with chatIntervalTicks: {chatIntervalTicks}");
                    pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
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
            Scribe_Values.Look(ref tableSurfaceCell, "tableSurfaceCell", IntVec3.Invalid);
            Scribe_Values.Look(ref chairSeatCell, "chairSeatCell", IntVec3.Invalid);
            Scribe_Values.Look(ref dineStarted, "dineStarted", false);
        }
    }

}

