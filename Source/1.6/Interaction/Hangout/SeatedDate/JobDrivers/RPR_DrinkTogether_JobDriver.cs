using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_DrinkTogether_JobDriver : RPR_HangoutJobDriver
    {
        private const TargetIndex TableInd = TargetIndex.A;
        private const TargetIndex ChairInd = TargetIndex.B;
        private const TargetIndex IngestibleInd = TargetIndex.C;
        private Thing Table => job.GetTarget(TableInd).Thing;
        private Thing Chair => job.GetTarget(ChairInd).Thing;
        private Thing IngestibleSource => job.GetTarget(IngestibleInd).Thing;
        private IntVec3 tableSurfaceCell = IntVec3.Invalid;
        private IntVec3 chairSeatCell = IntVec3.Invalid;
        private bool ingestStarted = false;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Drink date for {pawn.LabelShort}. JobDef : {job.def.defName}");
            if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(job.GetTarget(TargetIndex.B).Thing, pawn, out var cell))
            {
                cell = job.GetTarget(TargetIndex.B).Cell;
            }
            chairSeatCell = cell;
            tableSurfaceCell = Table.OccupiedRect().ClosestCellTo(cell);
            if (!pawn.ReserveSittableOrSpot(cell, job)) return false;
            if (!pawn.Reserve(IngestibleSource, job, 10, job.count, null, errorOnFailed)) return false;
            Log.Message($"Everything reserved for {pawn.LabelShort} | jobcount: {job.count}");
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
            yield return MakeSitDownAndWait(chairSeatCell);
            yield return Toils_General.DoAtomic(delegate
            {
                ingestStarted = true;
            });
            yield return NurseDrinkOnDate(pawn, IngestibleInd, tableSurfaceCell)
                .FailOn((Toil x) => !IngestibleSource.Spawned && (pawn.carryTracker == null || pawn.carryTracker.CarriedThing != IngestibleSource))
                .FailOnCannotTouch(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_Ingest.FinalizeIngest(pawn, IngestibleInd);
            yield return MakeSocializeToil(IntVec3.Invalid);
            yield return Toils_General.Wait(1);
        }

        public override bool ModifyCarriedThingDrawPos(ref Vector3 drawPos, ref bool flip)
        {
            if (!ingestStarted) return false;
            return JobDriver_Ingest.ModifyCarriedThingDrawPosWorker(ref drawPos, ref flip, tableSurfaceCell, pawn);
        }

        private const int NurseToilTick = 2000;
        protected Toil NurseDrinkOnDate(Pawn chewer, TargetIndex ingestibleInd, IntVec3 earSurfaceCell)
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
                    actor.jobs.curDriver.ticksLeftThisToil = NurseToilTick;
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
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || partner.Dead || !partner.Spawned)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (toil.actor.IsHashIntervalTick(ChitchatInterval, delta))
                    toil.actor.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
                toil.actor.GainComfortFromCellIfPossible(delta);
            };
            //toil.WithProgressBar(ingestibleInd, delegate
            //{
            //    Thing thing = toil.actor.CurJob.GetTarget(ingestibleInd).Thing;
            //    return (thing == null) ? 1f : (1f - (float)toil.actor.jobs.curDriver.ticksLeftThisToil / NurseToilTick);
            //});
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
            Scribe_Values.Look(ref ingestStarted, "ingestStarted", false);
        }
    }

}






//using Verse.AI;
//using RimWorld;
//using System;
//using System.Collections.Generic;
//using UnityEngine;
//using Verse;
//using Verse.AI.Group;

//namespace Maux36.RimPsyche.Relationship
//{
//    public class RPR_DrinkTogether_JobDriver : RPR_JobDriver_Date
//    {
//        private const TargetIndex GatherSpotParentInd = TargetIndex.A;
//        private const TargetIndex ChairOrSpotInd = TargetIndex.B;
//        private const TargetIndex OptionalIngestibleInd = TargetIndex.C;
//        private RPR_SeatedDateKind kind = RPR_SeatedDateKind.Relax;
//        private Thing GatherSpotParent => job.GetTarget(TargetIndex.A).Thing;
//        private bool HasIngestible => job.GetTarget(TargetIndex.C).HasThing;
//        private Thing Item => TargetC.Thing;
//        private bool IsDrink => HasIngestible && Item.def.ingestible?.nurseable == true;
//        private bool IsMeal => HasIngestible && !IsDrink;
//        private IntVec3 ClosestGatherSpotParentCell => GatherSpotParent.OccupiedRect().ClosestCellTo(pawn.Position);
//        private bool Carrying => pawn.carryTracker?.CarriedThing != null;

//        public override bool TryMakePreToilReservations(bool errorOnFailed)
//        {
//            if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(job.GetTarget(TargetIndex.B).Thing, pawn, out var cell))
//            {
//                cell = job.GetTarget(TargetIndex.B).Cell;
//            }
//            if (!pawn.ReserveSittableOrSpot(cell, job)) return false;
//            if (HasIngestible && !pawn.Reserve(Item, job, 10, job.count, null, errorOnFailed)) return false;
//            return true;
//        }

//        protected override IEnumerable<Toil> MakeNewToils()
//        {
//            this.EndOnDespawnedOrNull(TargetIndex.A);
//            this.EndOnDespawnedOrNull(TargetIndex.B);
//            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
//            yield return Toils_General.DoAtomic(delegate
//            {
//                if (IsDrink)
//                {
//                    kind = RPR_SeatedDateKind.Drink;
//                }
//                else if (IsMeal)
//                {
//                    kind = RPR_SeatedDateKind.Dine;
//                }
//            });
//            if (HasIngestible)
//            {
//                yield return Toils_Goto.GotoThing(TargetIndex.C, PathEndMode.ClosestTouch).FailOnDespawnedNullOrForbidden(ItemInd);
//            }
//            yield return Toils_Ingest.PickupIngestible(TargetIndex.A, pawn);
//            yield return MakeGatherToil();
//            yield return MakeMillAroundToil();
//            yield return Toils_Ingest.CarryIngestibleToChewSpot(pawn, ItemInd).FailOnDestroyedOrNull(ItemInd);
//            yield return Toils_Ingest.FindAdjacentEatSurface(TargetIndex.C, ItemInd);

//            Toil gather = MakeGatherToil();
//            Toil socialize = MakeSocializeToil(faceSpot: false);
//            Toil finish = Toils_General.Wait(1);

//            // Nursed drinks sip through the whole social toil.
//            if (IsDrink) Toils_Ingest.AddIngestionEffects(socialize, pawn, ItemInd, TargetIndex.None);

//            // --- acquire ---
//            if (IsDrink) yield return Toils_Haul.StartCarryThing(ItemInd);
//            else yield return Toils_Ingest.PickupIngestible(ItemInd, pawn);

//            // --- rendezvous ---
//            yield return gather;
//            yield return Toils_Goto.GotoCell(SeatInd, PathEndMode.OnCell);

//            // --- meal, if any ---
//            yield return Toils_Jump.JumpIf(socialize, () => !IsMeal || !Carrying);
//            yield return Toils_Ingest.ChewIngestible(pawn, 1.5f, ItemInd,
//                job.GetTarget(SpotInd).HasThing ? SpotInd : TargetIndex.None);
//            yield return Toils_Ingest.FinalizeIngest(pawn, ItemInd);

//            // --- linger ---
//            yield return socialize;

//            // --- drink resolves at the end ---
//            yield return Toils_Jump.JumpIf(finish, () => !IsDrink || !Carrying);
//            yield return Toils_Ingest.FinalizeIngest(pawn, ItemInd);
//            yield return finish;
//        }

//        public override bool ModifyCarriedThingDrawPos(ref Vector3 drawPos, ref bool flip)
//        {
//            return JobDriver_Ingest.ModifyCarriedThingDrawPosWorker(ref drawPos, ref flip, SpotCell, pawn);
//        }
//        public override void ExposeData()
//        {
//            base.ExposeData();
//            Scribe_Values.Look(ref joygainfactor, "balancebuilding_joygainfactor", 1.0f);
//            Scribe_Values.Look(ref tickProgress, "balancebuilding_tickProgress", 0);
//            Scribe_Values.Look(ref workoutIndex, "balancebuilding_workoutIndex", -1);
//            Scribe_Values.Look(ref memoryFactor, "balancebuilding_memoryFactor", 1f);
//            Scribe_Values.Look(ref workoutEfficiencyValue, "balancebuilding_workoutEfficiencyValue", 1f);
//            Scribe_Values.Look(ref pawnOffset, "balancebuilding_pawnOffset", Vector3.zero);
//            Scribe_Values.Look(ref lyingRotation, "balancebuilding_lyingRotation", Rot4.Invalid);
//        }
//    }

//}

