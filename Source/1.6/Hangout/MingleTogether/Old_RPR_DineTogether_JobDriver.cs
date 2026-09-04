//using RimWorld;
//using System;
//using System.Collections.Generic;
//using UnityEngine;
//using Verse;
//using Verse.AI;
//using Verse.AI.Group;

//namespace Maux36.RimPsyche.Relationship
//{
//    public abstract class RPR_JobDriver_Date : JobDriver
//    {
//        protected const TargetIndex SpotInd = TargetIndex.A;
//        protected const int ChitchatInterval = 320;
//        protected const float ArrivalRadius = 5f;

//        protected RPR_DineTogether_HangoutLord LordJob =>
//            pawn.GetLord()?.LordJob as RPR_DineTogether_HangoutLord;

//        protected IntVec3 SpotCell
//        {
//            get
//            {
//                LocalTargetInfo t = job.GetTarget(SpotInd);
//                if (t.HasThing && t.Thing.Spawned)
//                    return t.Thing.OccupiedRect().ClosestCellTo(pawn.Position);
//                return LordJob?.Anchor ?? pawn.Position;
//            }
//        }

//        /// Walk to the rendezvous and mill about until both pawns have arrived.
//        protected Toil MakeGatherToil()
//        {
//            Toil toil = ToilMaker.MakeToil("RPR_DateGather");
//            toil.defaultCompleteMode = ToilCompleteMode.Never;
//            toil.socialMode = RandomSocialMode.Normal;
//            toil.tickIntervalAction = delegate (int delta)
//            {
//                var lj = LordJob;
//                if (lj == null) { EndJobWith(JobCondition.Incompletable); return; }

//                IntVec3 anchor = lj.Anchor;
//                if (!anchor.IsValid) { EndJobWith(JobCondition.Incompletable); return; }

//                if (pawn.Position.InHorDistOf(anchor, ArrivalRadius))
//                    lj.Notify_Arrived(pawn);

//                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
//                {
//                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, anchor, 4f,
//                        (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p),
//                        Danger.None);
//                    if (c.IsValid && c != pawn.Position)
//                        pawn.pather.StartPath(c, PathEndMode.OnCell);
//                }
//            };
//            toil.AddEndCondition(() =>
//                (LordJob?.CheckDateStart() ?? false) ? JobCondition.Succeeded : JobCondition.Ongoing);
//            return toil;
//        }

//        /// Shared social behaviour. Never self-completes — the lord decides when it's over.
//        protected Toil MakeSocializeToil(bool faceSpot)
//        {
//            Toil toil = ToilMaker.MakeToil("RPR_DateSocialize");
//            toil.defaultCompleteMode = ToilCompleteMode.Never;
//            toil.handlingFacing = true;
//            toil.socialMode = RandomSocialMode.SuperActive;
//            toil.tickIntervalAction = delegate (int delta)
//            {
//                Pawn partner = LordJob?.Other(pawn);
//                if (partner == null || partner.Dead || !partner.Spawned)
//                {
//                    EndJobWith(JobCondition.Incompletable);
//                    return;
//                }

//                if (faceSpot) pawn.rotationTracker.FaceCell(SpotCell);
//                else          pawn.rotationTracker.FaceTarget(partner);

//                pawn.GainComfortFromCellIfPossible(delta);
//                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);

//                if (pawn.IsHashIntervalTick(ChitchatInterval, delta))
//                    pawn.interactions.TryInteractWith(partner, InteractionDefOf.Chitchat);
//            };
//            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
//            return toil;
//        }
//    }

//    public class RPR_JobDriver_DateSeated : RPR_JobDriver_Date
//    {
//        private const TargetIndex ItemInd = TargetIndex.A;
//        private const TargetIndex SeatInd = TargetIndex.B;

//        private bool HasChair => job.GetTarget(SeatInd).HasThing;
//        private bool HasItem  => job.GetTarget(ItemInd).HasThing;
//        private Thing Item    => job.GetTarget(ItemInd).Thing;
//        private bool IsDrink  => HasItem && (Item.def.ingestible?.nurseable ?? false);
//        private bool IsMeal   => HasItem && !IsDrink;
//        private bool Carrying => pawn.carryTracker?.CarriedThing != null;

//        public override bool TryMakePreToilReservations(bool errorOnFailed)
//        {
//            if (!HasChair || !Toils_Ingest.TryFindFreeSittingSpotOnThing(
//                    job.GetTarget(SeatInd).Thing, pawn, out IntVec3 cell))
//            {
//                cell = job.GetTarget(SeatInd).Cell;
//            }
//            if (!pawn.ReserveSittableOrSpot(cell, job)) return false;

//            if (HasItem && !pawn.Reserve(job.GetTarget(ItemInd), job,
//                    1, job.count > 0 ? job.count : -1, null, errorOnFailed))
//                return false;

//            return true;
//        }

//        protected override IEnumerable<Toil> MakeNewToils()
//        {
//            this.FailOn(() => LordJob == null);
//            if (job.GetTarget(SpotInd).HasThing) this.EndOnDespawnedOrNull(SpotInd);
//            if (HasChair) this.EndOnDespawnedOrNull(SeatInd);

//            Toil gather    = MakeGatherToil();
//            Toil socialize = MakeSocializeToil(faceSpot: false);
//            Toil finish    = Toils_General.Wait(1);

//            // Nursed drinks sip through the whole social toil.
//            if (IsDrink) Toils_Ingest.AddIngestionEffects(socialize, pawn, ItemInd, TargetIndex.None);

//            // --- acquire ---
//            yield return Toils_Jump.JumpIf(gather, () => !HasItem || (LordJob?.Started ?? false));
//            this.FailOnDestroyedNullOrForbidden(ItemInd);
//            yield return Toils_Goto.GotoThing(ItemInd, PathEndMode.ClosestTouch)
//                .FailOnSomeonePhysicallyInteracting(ItemInd);
//            if (IsDrink) yield return Toils_Haul.StartCarryThing(ItemInd);
//            else         yield return Toils_Ingest.PickupIngestible(ItemInd, pawn);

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
//    }

//    public class RPR_JobDriver_DateWander : RPR_JobDriver_Date
//    {
//        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

//        protected override IEnumerable<Toil> MakeNewToils()
//        {
//            this.FailOn(() => LordJob == null);
//            if (job.GetTarget(SpotInd).HasThing) this.EndOnDespawnedOrNull(SpotInd);

//            yield return MakeGatherToil();

//            Toil stroll = MakeSocializeToil(faceSpot: false);
//            Action<int> baseTick = stroll.tickIntervalAction;
//            stroll.tickIntervalAction = delegate (int delta)
//            {
//                baseTick(delta);

//                Pawn partner = LordJob?.Other(pawn);
//                if (partner == null) return;

//                // Drift around the partner rather than a fixed point.
//                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(150, delta))
//                {
//                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, partner.Position, 5f,
//                        (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p),
//                        Danger.None);
//                    if (c.IsValid && c != pawn.Position)
//                        pawn.pather.StartPath(c, PathEndMode.OnCell);
//                }
//            };
//            yield return stroll;
//        }
//    }
//}

