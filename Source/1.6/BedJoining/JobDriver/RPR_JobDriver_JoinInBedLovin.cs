using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    //Bed joining: for a love partners who doesn't share the bed.
    //Follow the vanilla lovin logic.
    public class RPR_JobDriver_JoinInBedLovin : RPR_Hookup_SexBase
    {
        private bool waiting;
        private readonly TargetIndex BedInd = TargetIndex.B;
        private Building_Bed Bed => (Building_Bed)(Thing)job.GetTarget(BedInd);
        public override void Notify_Starting()
        {
            base.Notify_Starting();
            skipLog = true;
            isInitiator = Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin; //The joiner is the initiator
        }
        public override string GetReport()
        {
            if (waiting) return "RPR_JoinInBedWaiting".Translate(Partner.Named("PARTNER"));
            return base.GetReport();
        }
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message($"{pawn.LabelShort} called TryMakeActivityReservations");
            if (!base.TryMakeActivityReservations(errorOnFailed)) return false;
            return pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed);
        }
        //Outcome handled by the lovin toil's finish action. The base ApplyOutcome shouldn't be called.
        protected override void ApplyOutcome() { }
        protected override void SetupConditions()
        {
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnForbidden(BedInd);
            this.FailOn(() => !Partner.health.capacities.CanBeAwake);
            //Bed owner can be the initiator too (MTB lovin)
            //The owner runs keepLyingDown, the other pawn (joiner) runs KeepLyingDownAsJoiner
            if (Bed.IsOwner(pawn))
            {
                this.KeepLyingDown(BedInd);
            }
            else
            {
                this.KeepLyingDownAsJoiner(BedInd);
            }
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            Toil gotoBed = RPR_BedJoiningUtility.GotoBedAndJoin(BedInd); //Joiner going to bed toil
            gotoBed.FailOn(() => Partner.CurrentBed() != Bed);
            Toil setupToil = ToilMaker.MakeToil("MakeNewToils");
            setupToil.initAction = delegate
            {
                //Joining
                if (isInitiator)
                {
                    Job newJob = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, pawn, Bed);
                    Partner.jobs.StartJob(newJob, JobCondition.InterruptForced);
                    activityStartTick = Find.TickManager.TicksGame;
                    durationTicks = (int)(2500f * Mathf.Clamp(Rand.Range(0.1f, 1.1f), 0.1f, 2f));
                    Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                    PsychicBonidng(pawn, Partner); //TryCreatePsychicBondBetween postfix handles relationship promotion for lovin
                    //Prevent New Lovin toil from starting for 5000 ticks
                    pawn.mindState.canLovinTick = Find.TickManager.TicksGame + 5000;
                    Partner.mindState.canLovinTick = Find.TickManager.TicksGame + 5000;
                }
                //Joined
                else
                {
                    activityStartTick = Find.TickManager.TicksGame;
                    durationTicks = 9999999;
                }
            };
            setupToil.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return Toils_Jump.JumpIf(setupToil, () => !isInitiator); //Joined partner. The initiator starts partner's job when the partner is in bed
            yield return Toils_Jump.JumpIf(setupToil, () => Partner.CurrentBed() == Bed && pawn.Position == RestUtility.GetBedSleepingSlotPosFor(pawn, Bed)); //Both already in the bed (vanilla MTB lovin)
            yield return Toils_Jump.JumpIf(gotoBed, () => Partner.CurrentBed() == Bed); //If Partner in bed, go to bed
            Toil approach = ToilMaker.MakeToil("RPR_ApproachPartnerBed");
            approach.initAction = delegate
            {
                waiting = true;
                pawn.pather.StartPath(Bed, PathEndMode.Touch);
            };
            approach.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            approach.FailOn(() =>
            {
                Job partnerJob = Partner.CurJob;
                return partnerJob?.def != JobDefOf.LayDown || partnerJob.GetTarget(TargetIndex.A).Thing != Bed;
            });
            yield return approach;
            Toil wait = ToilMaker.MakeToil("RPR_JoiningPartnerInBed");
            wait.defaultCompleteMode = ToilCompleteMode.Delay;
            wait.defaultDuration = 2500;
            wait.socialMode = RandomSocialMode.Normal;
            wait.FailOn(() =>
            {
                if (ticksLeftThisToil <= 0) return true;
                Job partnerJob = Partner.CurJob;
                return partnerJob?.def != JobDefOf.LayDown || partnerJob.GetTarget(TargetIndex.A).Thing != Bed;
            });
            wait.initAction = () =>
            {
                job.locomotionUrgency = LocomotionUrgency.Amble;
            };
            wait.tickIntervalAction = delegate (int delta)
            {
                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, Bed.Position, 4f, (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p), Danger.None);
                    if (c.IsValid && c != pawn.Position)
                    {
                        pawn.pather.StartPath(c, PathEndMode.OnCell);
                    }
                }
            };
            wait.tickAction = delegate
            {
                if (!Partner.pather.Moving && Partner.CurrentBed() == Bed)
                {
                    job.locomotionUrgency = LocomotionUrgency.Sprint;
                    ReadyForNextToil();
                }
            };
            wait.AddFinishAction(delegate
            {
                waiting = false;
            });
            yield return wait;
            yield return gotoBed;
            yield return setupToil;
            //LaydownToil never ends on its own. Joiner's duration tick triggers BaseDriver's ActivityElapsed case.
            //partnerDriver.EndJobWith(JobCondition.Succeeded) is run and pawn job also goes JobCondition.Succeeded;
            //However it ends, Job cleaning runs and then calls ToilOutcome.
            Toil toil2 = Bed.IsOwner(pawn)
                ? Toils_LayDown.LayDown(BedInd, hasBed: true, lookForOtherJobs: false, canSleep: false, gainRestAndHealth: false) //The owner lies in their own bed.
                : RPR_BedJoiningUtility.LayDownAsJoiner(BedInd, lookForOtherJobs: false, canSleep: false, gainRestAndHealth: false); //The joiner needs the joined laydown
            //ChangeToGetJoined
            toil2.FailOn(() => Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin);
            toil2.AddPreTickIntervalAction(delegate (int delta)
            {
                if (pawn.IsHashIntervalTick(100, delta))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            });
            AddLovinToilOutcome(toil2, PartnerInd);
            toil2.socialMode = RandomSocialMode.Off;
            yield return toil2;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref waiting, "waiting", false);
        }
    }
}
