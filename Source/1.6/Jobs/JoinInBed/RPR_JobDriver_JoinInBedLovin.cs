using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobDriver_JoinInBedLovin : JobDriver_Lovin
    {
        private int ticksLeft;
        private TargetIndex BedInd = TargetIndex.A;
        private TargetIndex PartnerInd = TargetIndex.B;
        private Pawn Partner => (Pawn)(Thing)job.GetTarget(PartnerInd);
        private Building_Bed Bed => (Building_Bed)(Thing)job.GetTarget(BedInd);
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed))
            {
                if (pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed))
                {
                    return true;
                }
            }
            return false;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOn(() => !Partner.health.capacities.CanBeAwake);

            if (Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin)
            {
                this.KeepLyingDownJoin(BedInd);
            }
            else
            {
                this.KeepLyingDown(BedInd);
            }
            yield return RPR_LovinUtility.GotoBedAndJoin(BedInd);
            Toil toil = ToilMaker.MakeToil("MakeNewToils");
            toil.initAction = delegate
            {
                //Joining
                if (Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin)
                {
                    Job newJob = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, Bed, pawn);
                    Partner.jobs.StartJob(newJob, JobCondition.InterruptForced);
                    ticksLeft = (int)(2500f * Mathf.Clamp(Rand.Range(0.1f, 1.1f), 0.1f, 2f));
                    Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                    if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, Partner) && InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween(pawn, Partner) && (PawnUtility.ShouldSendNotificationAbout(pawn) || PawnUtility.ShouldSendNotificationAbout(Partner)))
                    {
                        Find.LetterStack.ReceiveLetter("LetterPsychicBondCreatedLovinLabel".Translate(), "LetterPsychicBondCreatedLovinText".Translate(pawn.Named("BONDPAWN"), Partner.Named("OTHERPAWN")), LetterDefOf.PositiveEvent, new LookTargets(pawn, Partner));
                    }
                    //Prevent New Lovin toil from starting for 5000 ticks
                    pawn.mindState.canLovinTick = Find.TickManager.TicksGame + 5000;
                    Partner.mindState.canLovinTick = Find.TickManager.TicksGame + 5000;
                }
                //Joined
                else
                {
                    ticksLeft = 9999999;
                }
            };
            toil.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return toil;
            Toil toil2 = RPR_LovinUtility.LayDownJoined(BedInd, lookForOtherJobs: false, canSleep: false, gainRestAndHealth: false);
            //ChangeToGetJoined
            toil2.FailOn(() => Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin);
            toil2.AddPreTickIntervalAction(delegate (int delta)
            {
                ticksLeft -= delta;
                if (ticksLeft <= 0)
                {
                    ReadyForNextToil();
                }
                else if (pawn.IsHashIntervalTick(100, delta))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            });
            toil2.AddLovinOutcome(PartnerInd);
            toil2.socialMode = RandomSocialMode.Off;
            yield return toil2;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ticksLeft, "ticksLeft", 0);
        }
    }
}
