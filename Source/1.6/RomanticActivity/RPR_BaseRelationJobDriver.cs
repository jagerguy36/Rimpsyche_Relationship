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
        protected const TargetIndex LocationInd = TargetIndex.B;
        protected const TargetIndex AdditionalInd = TargetIndex.C;
        protected IntVec3 LocationCell => job.GetTarget(LocationInd).Cell;
        protected const float ArrivalRadius = 5f;
        private const int GatherTimeoutTicks = 7500;

        //job settings. Set after StartJob, so must be read in toil delegates and not while building toils
        public bool isRomantic;
        public bool isInitiator;
        public bool skipLog;
        public string activityName;

        // pawn and partner progress state
        public bool arrived;
        public bool ready;
        public bool partnerArrived;
        public bool partnerReady;

        // pawn state
        public float score;
        public bool partnerJobKilled = false;
        // job state
        protected int activityStartTick = -1;
        protected int durationTicks = 0;
        // end state
        public bool outcomeHandled = false;

        public override void Notify_Starting()
        {
            base.Notify_Starting();
        }
        public Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        public RPR_BaseRelationJobDriver PartnerDriver => Partner?.jobs?.curDriver is RPR_BaseRelationJobDriver driver && driver.Partner == pawn ? driver : null;
        protected bool ActivityStarted => activityStartTick >= 0;
        protected bool ActivityElapsed => activityStartTick >= 0 && Find.TickManager.TicksGame - activityStartTick >= durationTicks;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Very base TryMakePreToilReservations called by {pawn.LabelShort}. jobdef: {job.def.defName}");
            pawn.compPsyche()?.TryClaimBusy(); //Should already be checked
            AddFinishAction(_ => pawn.compPsyche()?.ReleaseBusy()); // For jobs that ends before makeToil runs
            Log.Message("a");
            Log.Message($"Partner exists? {Partner != null}");
            if (!pawn.Reserve(Partner, job, 1, 0, null, errorOnFailed)) return false;
            Log.Message("b");
            return TryMakeActivityReservations(errorOnFailed);
        }
        protected abstract bool TryMakeActivityReservations(bool errorOnFailed);
        protected virtual void SetupConditions() { }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddFinishAction((condition) => {
                pawn.compPsyche()?.ReleaseBusy();
                if (condition != JobCondition.Succeeded && PartnerDriver != null)
                    PartnerDriver.partnerJobKilled = true;
            });
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOn(() => ShouldBeCalledOff());
            this.AddEndCondition(() =>
            {
                if (ActivityElapsed)
                {
                    if (outcomeHandled)
                        return JobCondition.Succeeded;
                    ApplyOutcome();
                    outcomeHandled = true;
                    var partnerDriver = PartnerDriver;
                    if (PartnerDriver != null)
                    {
                        partnerDriver.outcomeHandled = outcomeHandled;
                        partnerDriver.EndJobWith(JobCondition.Succeeded);
                    }
                    return JobCondition.Succeeded;
                }
                return JobCondition.Ongoing;
            });
            SetupConditions();
            foreach (Toil toil in MakeActivityToils()) yield return toil;
        }
        protected virtual void SetupDurationTicks()
        {
            durationTicks = 2500;
        }
        protected abstract IEnumerable<Toil> MakeActivityToils();
        protected abstract void RecordInteraction(List<RulePackDef> extraSentencePacks = null);
        protected abstract void ApplyOutcome();

        // Toils
        protected Toil MakeGatherToil(IntVec3 destination, bool reserve = true)
        {
            Toil toil = ToilMaker.MakeToil("RPR_GatherForActivity");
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
            toil.AddFinishAction(() =>NotifyArrived());
            return toil;
        }
        protected void NotifyArrived()
        {
            arrived = true;
            if(PartnerDriver != null)
            {
                PartnerDriver.partnerArrived = true;
                if (PartnerDriver.arrived) partnerArrived = true;
            }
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
                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, destination, 4f, (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p), Danger.None);
                    if (c.IsValid && c != pawn.Position)
                    {
                        pawn.pather.StartPath(c, PathEndMode.OnCell);
                    }
                }
            };
            toil.tickAction = delegate
            {
                if (partnerArrived)
                {
                    job.locomotionUrgency = LocomotionUrgency.Sprint;
                    pawn.jobs.curDriver.ReadyForNextToil();
                }
            };
            return toil;
        }

        protected Toil MakeGetReadyAndWaitToil(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_GetReadyAndWait");
            toil.initAction = delegate
            {
                NotifyReady();
                pawn.pather.StopDead();
            };
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            if (destination.IsValid)
            {
                toil.handlingFacing = true;
                toil.tickAction = delegate
                {
                    pawn.rotationTracker.FaceTarget(destination);
                    if (CheckForStart())
                        pawn.jobs.curDriver.ReadyForNextToil();
                };
            }
            else
            {
                toil.tickAction = delegate
                {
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
            if (ActivityStarted) return true;
            if (!ready || !partnerReady) return false;
            SetupDurationTicks();
            activityStartTick = Find.TickManager.TicksGame;
            PartnerDriver.durationTicks = durationTicks;
            PartnerDriver.activityStartTick = activityStartTick;
            Log.Message($"Start checked on {pawn.LabelShort} side");
            return true;
        }

        // Conditions
        protected virtual bool ShouldBeCalledOff()
        {
            if (partnerJobKilled) { Log.Message($"ShouldBeCalledOff triggered on {pawn.LabelShort} side. 1"); return true; }
            if (pawn.Map != Partner.Map) { Log.Message($"ShouldBeCalledOff triggered on {pawn.LabelShort} side. 2"); return true; }
            // Duty no longer okay
            if (!RPR_InteractionUtility.PawnDutyAlright(pawn)) { Log.Message($"ShouldBeCalledOff triggered on {pawn.LabelShort} side. 3"); return true; }
            // Someone never made it to the rendezvous in time.
            int now = Find.TickManager.TicksGame;
            if (!ActivityStarted && now - startTick > GatherTimeoutTicks) { Log.Message($"ShouldBeCalledOff triggered on {pawn.LabelShort} side. 4"); return true; }
            return false;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref isRomantic, "isRomantic");
            Scribe_Values.Look(ref isInitiator, "isInitiator");
            Scribe_Values.Look(ref skipLog, "skipLog");
            Scribe_Values.Look(ref activityName, "activityName", "default");

            Scribe_Values.Look(ref arrived, "arrived");
            Scribe_Values.Look(ref ready, "ready");
            Scribe_Values.Look(ref partnerArrived, "partnerArrived");
            Scribe_Values.Look(ref partnerReady, "partnerReady");

            Scribe_Values.Look(ref score, "score");
            Scribe_Values.Look(ref partnerJobKilled, "partnerJobKilled");
            Scribe_Values.Look(ref activityStartTick, "activityStartTick", -1);
            Scribe_Values.Look(ref durationTicks, "durationTicks", 0);
        }
    }

}
