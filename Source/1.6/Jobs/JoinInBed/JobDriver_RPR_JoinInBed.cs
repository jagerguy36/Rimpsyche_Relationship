using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class JobDriver_RPR_JoinInBed : JobDriver_LayDown
    {
        public const TargetIndex PartnerInd = TargetIndex.B;
        private Pawn Partner => (Pawn)(Thing)job.GetTarget(PartnerInd);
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
            yield return GotoBedAndJoin(BedOrRestSpotIndex);
            yield return Toils_Reserve.Release(PartnerInd);
            yield return LayDownJoined(BedOrRestSpotIndex, LookForOtherJobs, CanSleep, CanRest);
        }
        public static Toil GotoBedAndJoin(TargetIndex bedIndex)
        {
            Toil gotoBed = ToilMaker.MakeToil("GotoBed");
            gotoBed.initAction = delegate
            {
                Pawn actor = gotoBed.actor;
                Building_Bed bed = (Building_Bed)actor.CurJob.GetTarget(bedIndex).Thing;
                IntVec3 bedSleepingSlotPosFor = RestUtility.GetBedSleepingSlotPosFor(actor, bed);
                if (actor.Position == bedSleepingSlotPosFor)
                {
                    actor.jobs.curDriver.ReadyForNextToil();
                }
                else
                {
                    actor.pather.StartPath(bedSleepingSlotPosFor, PathEndMode.OnCell);
                }
            };
            gotoBed.tickIntervalAction = delegate
            {
                Pawn actor = gotoBed.actor;
                Building_Bed building_Bed = (Building_Bed)actor.CurJob.GetTarget(bedIndex).Thing;
                Pawn curOccupantAt = building_Bed.GetCurOccupantAt(actor.pather.Destination.Cell);
                if (curOccupantAt != null && curOccupantAt != actor)
                {
                    actor.pather.StartPath(RestUtility.GetBedSleepingSlotPosFor(actor, building_Bed), PathEndMode.OnCell);
                }
            };
            gotoBed.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            FailOnJoinedBedNoLongerUsable(gotoBed, bedIndex);
            return gotoBed;
        }

        public static Toil LayDownJoined(TargetIndex bedOrRestSpotIndex, bool lookForOtherJobs, bool canSleep = true, bool gainRestAndHealth = true)
        {
            Toil layDown = ToilMaker.MakeToil("LayDown");
            layDown.initAction = delegate
            {
                Pawn actor = layDown.actor;
                actor.pather?.StopDead();
                Building_Bed building_Bed = (Building_Bed)actor.CurJob.GetTarget(bedOrRestSpotIndex).Thing;
                if (!building_Bed.OccupiedRect().Contains(actor.Position))
                {
                    Log.Error("Can't start LayDown toil because pawn is not in the bed. pawn=" + actor);
                    actor.jobs.EndCurrentJob(JobCondition.Errored);
                    return;
                }
                actor.jobs.posture = PawnPosture.LayingInBed;
                actor.mindState.lastBedDefSleptIn = building_Bed.def;
                PortraitsCache.SetDirty(actor);
                if (actor.mindState.applyBedThoughtsTick == 0)
                {
                    actor.mindState.applyBedThoughtsTick = Find.TickManager.TicksGame + Rand.Range(2500, 10000);
                    actor.mindState.applyBedThoughtsOnLeave = false;
                }
            };
            layDown.tickAction = delegate
            {
                Pawn actor = layDown.actor;
                Job curJob = actor.CurJob;
                JobDriver curDriver = actor.jobs.curDriver;
                Building_Bed bed = curJob.GetTarget(bedOrRestSpotIndex).Thing as Building_Bed;
                if (!curDriver.asleep)
                {
                    if (canSleep && (RestUtility.CanFallAsleep(actor) || curJob.forceSleep) && (actor.ageTracker.CurLifeStage.canVoluntarilySleep || curJob.startInvoluntarySleep))
                    {
                        curDriver.asleep = true;
                        curJob.startInvoluntarySleep = false;
                    }
                }
                else if (!canSleep || (RestUtility.ShouldWakeUp(actor) && !curJob.forceSleep))
                {
                    curDriver.asleep = false;
                }

                Toils_LayDown.ApplyBedRelatedEffects(actor, bed, curDriver.asleep, gainRestAndHealth, 1);
                if (lookForOtherJobs && actor.IsHashIntervalTick(211))
                {
                    actor.jobs.CheckForJobOverride();
                }
            };
            layDown.defaultCompleteMode = ToilCompleteMode.Never;
            FailOnJoinedBedNoLongerUsable(layDown, bedOrRestSpotIndex);

            layDown.AddFinishAction(delegate
            {
                Toils_LayDown.FinalizeLayingJob(layDown.actor, ((Building_Bed)layDown.actor.CurJob.GetTarget(bedOrRestSpotIndex).Thing), false);
            });
            return layDown;
        }
        public static void FailOnJoinedBedNoLongerUsable(Toil toil, TargetIndex bedIndex)
        {
            toil.FailOn(() => !CanUseRomanceParterBedNow(toil.actor.CurJob.GetTarget(bedIndex).Thing as Building_Bed, toil.actor));
            toil.AddFinishAction(delegate
            {
                Pawn pawn = toil.actor;
                Building_Bed building_Bed = (Building_Bed)toil.actor.CurJob.GetTarget(bedIndex).Thing;
                if (pawn.GetPosture().InBed() && !CanUseRomanceParterBedNow(building_Bed, pawn))
                {
                    RestUtility.KickOutOfBed(pawn, building_Bed);
                }
            });
        }
        public static bool CanUseRomanceParterBedNow(Building_Bed building_Bed, Pawn sleeper)
        {
            if(building_Bed == null) return false;
            if (!building_Bed.Spawned) return false;
            if (building_Bed.Map != sleeper.MapHeld) return false;
            if (building_Bed.IsBurning()) return false;
            if (!RestUtility.CanUseBedEver(sleeper, building_Bed.def)) return false;
            if (building_Bed.CompAssignableToPawn.IdeoligionForbids(sleeper)) return false;
            if (!building_Bed.AnyUnownedSleepingSlot) return false;
            if (!building_Bed.AnyUnoccupiedSleepingSlot && sleeper.CurrentBed() != building_Bed) return false;
            if (!sleeper.CanReserveAndReach(building_Bed, PathEndMode.OnCell, Danger.Some, building_Bed.SleepingSlotsCount, -1, null, false)) return false;
            if (building_Bed.IsForbidden(sleeper)) return false;
            Job curJob = sleeper.CurJob;
            if ((curJob == null || !curJob.ignoreForbidden) && !sleeper.Downed && building_Bed.IsForbidden(sleeper))
            {
                return false;
            }
            return true;
        }
    }
}
