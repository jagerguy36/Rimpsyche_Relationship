using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    //Bed joining is only possible between lovefriends.
    //Follow the vanilla lovin logic.
    public class RPR_JobDriver_JoinInBedLovin : RPR_Hookup_SexBase
    {
        private int ticksLeft;
        private bool bondCreated = false;
        private readonly TargetIndex BedInd = TargetIndex.B;
        private Building_Bed Bed => (Building_Bed)(Thing)job.GetTarget(BedInd);
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message($"{pawn.LabelShort} called TryMakeActivityReservations");
            if (!base.TryMakeActivityReservations(errorOnFailed)) return false;
            Log.Message($"{pawn.LabelShort} past base");
            if (pawn.Reserve(Partner, job, 1, -1, null, errorOnFailed))
            {
                Log.Message($"{pawn.LabelShort} reserved parter");
                return pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed);
            }
            return false;
        }
        protected override void SetupConditions()
        {
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnForbidden(BedInd);
            this.FailOn(() => !Partner.health.capacities.CanBeAwake);
            //Joining
            if (Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin)
            {
                this.KeepLyingDownJoin(BedInd);
            }
            //Joined
            else
            {
                this.KeepLyingDown(BedInd);
            }
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return RPR_LovinUtility.GotoBedAndJoin(BedInd);
            Toil toil = ToilMaker.MakeToil("MakeNewToils");
            toil.initAction = delegate
            {
                //Joining
                if (Partner.CurJob?.def != DefOfRPR.RPR_JoinInBedLovin)
                {
                    Job newJob = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, pawn, Bed);
                    Partner.jobs.StartJob(newJob, JobCondition.InterruptForced);
                    ticksLeft = (int)(2500f * Mathf.Clamp(Rand.Range(0.1f, 1.1f), 0.1f, 2f));
                    Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.InitiatedLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                    bondCreated = PsychicBonidng(pawn, Partner);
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
            toil2.AddFinishAction(delegate
            {
                GiveMemory(pawn, Partner);
                RecordHistory(pawn, Partner);
                ApplyTickCooldown(pawn, Partner);
                PregnancyCheck(pawn, Partner);
                if (bondCreated)
                    RPR_Utility.BondAndBecomeLovers(Partner, pawn, false); //The first pawns' bed is shared. Use the bed they are currently in.
            });
            toil2.socialMode = RandomSocialMode.Off;
            yield return toil2;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref bondCreated, "bondCreated", false);
            Scribe_Values.Look(ref ticksLeft, "ticksLeft", 0);
        }
    }
}
