using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_BaseRelationJobDriver : JobDriver
    {
        protected const TargetIndex PartnerInd = TargetIndex.A; // A: partner, B: location, C: additional
        protected const float ArrivalRadius = 5f;
        private const int GatherTimeoutTicks = 7500;

        // pawn and partner progress state
        public bool arrived;
        public bool ready;
        public bool partnerArrived;
        public bool partnerReady;
        protected int activityStartTick = -1;

        // pawn state
        public float score;
        public int convoCount;
        public bool linked;
        public bool isLeading;
        public bool shouldEnd;

        public override void Notify_Starting()
        {
            base.Notify_Starting();
            isLeading = (RPR_RelationJobDef)job.def.isLead;
        }
        public Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        public RPR_BaseRelationJobDriver PartnerDriver => Partner?.jobs?.curDriver is RPR_BaseRelationJobDriver driver && driver.Partner == pawn && driver.isLeading != isLeading ? driver : null;
        //private RPR_BaseRelationJobDriver LeadDriver => IsLead ? this : PartnerDriver;
        //protected bool ActivityStarted => LeadDriver is { activityStartTick: >= 0 };
        //protected bool ActivityElapsed => activityStartTick >= 0 && Find.TickManager.TicksGame - activityStartTick >= durationTicks;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            //if (pawn.compPsyche()?.NotifyJobStarted() != true) return false;
            pawn.compPsyche()?.TryClaimBusy(); //Should already be checked
            AddFinishAction(_ => pawn.compPsyche()?.ReleaseBusy()); // For jobs that ends before makeToil runs
            if (!pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed)) return false;
            return TryMakeActivityReservations(errorOnFailed);
        }
        protected abstract bool TryMakeActivityReservations(bool errorOnFailed);
        protected virtual int RollDurationTicks() => 2500;
        protected abstract Toil MakeActivityToil();
        protected abstract void ApplyOutcome(RPR_BaseRelationJobDriver partner);
        protected virtual void MakeFollowUp(out Job leadNext, out Job partnerNext)
        {
            leadNext = null;
            partnerNext = null;
        }
        protected abstract IEnumerable<Toil> MakeGatherToils();
        protected override IEnumerable<Toil> MakeNewToils()
        {
            AddFinishAction(_ => pawn.compPsyche()?.ReleaseBusy());
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOn(() => Partner.Downed);
            this.FailOn(() => shouldEnd);
            this.FailOn(() => !linked);
            this.FailOn(CalledOff);

            foreach (Toil toil in MakeGatherToils()) yield return toil;
            //GatherForActivity
            //MillAround
            //GetReady
            //GetReadyAndWait
            //DoActivity
            //Evaluate if isLeading
            //Finish
            yield return WrapActivity(MakeActivityToil());
            //Should make it a conditional toil jump
            if (isLeading) yield return FinishSessions();
        }
        protected Toil GatherForActivity(IntVec3 destination, bool reserve = true)
        {
            Toil toil = ToilMaker.MakeToil("GatherForActivity");
            toil.initAction = delegate
            {
                Pawn actor = toil.actor;
                if (reserve)
                {
                    actor.ReserveSittableOrSpot(destination, actor.CurJob);
                    actor.Map.pawnDestinationReservationManager.Reserve(actor, actor.CurJob, destination);
                }
                actor.pather.StartPath(destination, PathEndMode.Touch);
            };
            toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            toil.AddFinishAction(NotifyArrived);
            return toil;
        }
        protected void NotifyArrived()
        {
            arrived = true;
            PartnerDriver.partnerArrived = true;
        }
        protected Toil MakeMillAroundToil(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_MillAround");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.socialMode = RandomSocialMode.Normal;
            toil.initAction = () =>
            {
                job.locomotionUrgency = LocomotionUrgency.Amble;
            };
            toil.tickIntervalAction = delegate (int delta)
            {
                if (shouldEnd)
                {
                    Log.Message($"shouldEnd true for {GetActor().LabelShort}");
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, destination, 4f, (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p), Danger.None);
                    if (c.IsValid && c != pawn.Position)
                    {
                        pawn.Map.pawnDestinationReservationManager.Reserve(pawn, job, c);
                        pawn.pather.StartPath(c, PathEndMode.OnCell);
                    }
                }
                if (partnerArrived)
                {
                    job.locomotionUrgency = LocomotionUrgency.Sprint;
                    pawn.jobs.curDriver.ReadyForNextToil();
                }
            };
            return toil;
        }

        protected Toil GetReadyAndWait(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_GetReadyAndWait");
            toil.initAction = delegate
            {
                Log.Message($"GetReadyAndWait initiated for {pawn.LabelShort}");
                if (shouldEnd)
                {
                    Log.Message($"shouldEnd true for {GetActor().LabelShort}");
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                NotifyReady();
                pawn.pather.StopDead();
            };
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            if (destination.IsValid)
            {
                toil.handlingFacing = true;
                toil.tickAction = delegate
                {
                    if (shouldEnd)
                    {
                        Log.Message($"shouldEnd true for {GetActor().LabelShort}");
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    pawn.rotationTracker.FaceTarget(destination);
                    if (CheckForStart())
                        pawn.jobs.curDriver.ReadyForNextToil();
                };
            }
            else
            {
                toil.tickAction = delegate
                {
                    if (shouldEnd)
                    {
                        Log.Message($"shouldEnd true for {GetActor().LabelShort}");
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    if (CheckForStart())
                        pawn.jobs.curDriver.ReadyForNextToil();
                };
            }
            return toil;
        }
        protected void NotifyReady()
        {
            ready = true;
            PartnerDriver.partnerReady = true;
        }
        public bool CheckForStart()
        {
            if (activityStartTick >= 0) return true;
            if (!ready || !partnerReady) return false;
            activityStartTick = Find.TickManager.TicksGame;
            PartnerDriver.activityStartTick = activityStartTick;
            return true;
        }

        //-------Need to work from here----



        private Toil WrapActivity(Toil toil)
        {
            Action<int> inner = toil.tickIntervalAction;
            toil.tickIntervalAction = delta =>
            {
                inner?.Invoke(delta);
                if (isLeading && ActivityElapsed) ReadyForNextToil();
            };
            return toil;
        }
        // Success
        private Toil FinishSessions()
        {
            Toil toil = ToilMaker.MakeToil("FinishSessions");
            toil.defaultCompleteMode = ToilCompleteMode.Instant;
            toil.initAction = () =>
            {
                RPR_BaseRelationJobDriver partnerDriver = PartnerDriver;
                ApplyOutcome(partnerDriver);
                MakeFollowUp(out Job leadNext, out Job partnerNext);
                if (partnerDriver != null)
                {
                    if (partnerNext != null) Partner.jobs.jobQueue.EnqueueFirst(partnerNext);
                    Partner.jobs.EndCurrentJob(JobCondition.Succeeded);
                }
                if (leadNext != null) pawn.jobs.jobQueue.EnqueueFirst(leadNext);
            };
            return toil;
        }

        // fail

        private bool CalledOff()
        {
            if (!ActivityStarted && Find.TickManager.TicksGame - startTick > GatherTimeoutTicks) return true;
            if (!GatheringsUtility.AcceptableGameConditionsToContinueGathering(pawn.Map)) return true;
            return false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref arrived, "arrived");
            Scribe_Values.Look(ref ready, "ready");
            Scribe_Values.Look(ref partnerArrived, "partnerArrived");
            Scribe_Values.Look(ref partnerReady, "partnerReady");
            Scribe_Values.Look(ref score, "score");
            Scribe_Values.Look(ref convoCount, "convoCount");
            Scribe_Values.Look(ref linked, "linked");
            Scribe_Values.Look(ref activityStartTick, "activityStartTick", -1);
        }
    }


}
}
