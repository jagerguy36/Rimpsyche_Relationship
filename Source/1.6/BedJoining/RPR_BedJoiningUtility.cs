using RimWorld;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_BedJoiningUtility
    {
        //JoinInBed mod compat entrypoint.
        //Start its own job. Start the partner's job first and the joiner's.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool StartJoinInBedSex(Pawn joiner, Pawn partner, Building_Bed bed)
        {
            return false;
        }
        //Lovin job when there is a JoinInBed pawn
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Job JoinedLovinJob(Job lovinJob)
        {
            return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, lovinJob.targetA, lovinJob.targetB);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static float JoinInBedReceptiveFactor(Pawn partner)
        {
            return RPR_LovinUtility.ReceptiveFactor(partner);
        }
        public static bool WantsToJoinInBed(Pawn pawn, out bool sleepOnly)
        {
            sleepOnly = false;
            if (RPR_LovinUtility.NeedyForHookup(pawn)) return true;
            if (Rand.Chance(0.1f)) //small chance pawn just wants to sleep beside a partner
            {
                sleepOnly = true;
                return true;
            }
            return false;
        }
        public static Dictionary<int, float> tmpLovinScore = new Dictionary<int, float>();
        public static DirectPawnRelation ChooseJoinBedPartner(Pawn p, out Building_Bed joinBed, out bool sleepOnly)
        {
            joinBed = null;
            if (!WantsToJoinInBed(p, out sleepOnly)) return null;
            Building_Bed homeBed = p.ownership?.OwnedBed;
            var memories = p.needs?.mood?.thoughts?.memories?.Memories;
            float totalWeight = 0f;
            DirectPawnRelation picked = null; //null = home
            Building_Bed pickedBed = null;
            List<DirectPawnRelation> directRelations = p.relations.DirectRelations;
            bool lovinCounted = false;
            for (int i = 0; i < directRelations.Count; i++)
            {
                var rel = directRelations[i];
                if (!LovePartnerRelationUtility.IsLovePartnerRelation(rel.def)) continue;
                var otherPawn = rel.otherPawn;
                var opinion = p.relations.OpinionOf(otherPawn);
                bool isBedPartner = homeBed?.IsOwner(otherPawn) == true;
                Building_Bed bed = null;
                if (isBedPartner)
                {
                    //Bed sharing parter present.
                    if (!otherPawn.Spawned || otherPawn.Map != p.Map) continue;
                    Building_Bed otherBed = otherPawn.CurrentBed();
                    if (otherBed != null && otherBed != homeBed) continue; //Hospitalized | visiting etc
                }
                else
                {
                    if (opinion <= 20) continue;
                    if (otherPawn.Faction != Faction.OfPlayer) continue;
                    if (otherPawn.CurJob?.def != JobDefOf.LayDown) continue; //Lying down to sleep or rest, or on the way to bed
                    bed = otherPawn.CurJob.GetTarget(TargetIndex.A).Thing as Building_Bed;
                    if (bed == null || bed.Medical || !bed.IsOwner(otherPawn) || bed.IsOwner(p)) continue;
                    if (!bed.AnyUnownedSleepingSlot) continue;
                    if (sleepOnly)
                    {
                        if (!RPR_LovinUtility.IdeoAllowsLovin(p, otherPawn)) continue;
                    }
                    else if (!RPR_LovinUtility.CanHookupNow(p, otherPawn, joinInBed: true)) continue;
                    if (!IsValidRomanceParterBed(bed, p)) continue;
                }
                if (!lovinCounted)
                {
                    tmpLovinScore.Clear();
                    if (memories != null)
                    {
                        for (int m = 0; m < memories.Count; m++)
                        {
                            var mem = memories[m];
                            if (mem.def != ThoughtDefOf.GotSomeLovin || mem.otherPawn == null) continue;
                            int pawnId = mem.otherPawn.thingIDNumber;
                            if (!tmpLovinScore.ContainsKey(pawnId))
                                tmpLovinScore[pawnId] = 0f;
                            tmpLovinScore[pawnId] += 1f - mem.age / (float)mem.DurationTicks;
                        }
                    }
                    lovinCounted = true;
                }
                float relationWeight = rel.def == DefOfRPR.RPR_Lovefriend ? 1f : rel.def == PawnRelationDefOf.Spouse ? 2.5f : rel.def == PawnRelationDefOf.Fiance ? 2.4f : 2f;
                float opinionWeight = Mathf.Clamp01((opinion - 20f) / 60f);
                tmpLovinScore.TryGetValue(otherPawn.thingIDNumber, out float recentLovin); // Fresh: 0.25, half: 0.4, gone 1
                float recencyWeight = 1f / (1f + 3f * recentLovin);
                //Preference for own bed
                float homeWeight = 1f;
                if (isBedPartner)
                {
                    homeWeight = 1.5f;
                    rel = null;
                }
                float weight = relationWeight * opinionWeight * recencyWeight * homeWeight;
                if (weight <= 0f) continue;
                //Reservoir sampling
                totalWeight += weight;
                if (Rand.Chance(weight / totalWeight))
                {
                    picked = rel;
                    pickedBed = bed;
                }
            }
            joinBed = pickedBed;
            return picked;
        }
        //Choosing the bed (vanilla IsValidBedFor)
        public static bool IsValidRomanceParterBed(Building_Bed building_Bed, Pawn sleeper)
        {
            if (!CanUseRomanceParterBedNow(building_Bed, sleeper)) return false;
            if (!sleeper.CanReserveAndReach(building_Bed, PathEndMode.OnCell, Danger.Some, building_Bed.SleepingSlotsCount, -1, null, false)) return false;
            return true;
        }
        //Every tick (vanilla CanUseBedNow)
        public static bool CanUseRomanceParterBedNow(Building_Bed building_Bed, Pawn sleeper)
        {
            if (building_Bed == null) return false;
            if (!building_Bed.Spawned) return false;
            if (building_Bed.Map != sleeper.MapHeld) return false;
            if (building_Bed.IsBurning()) return false;
            if (sleeper.HarmedByVacuum && building_Bed.Position.GetVacuum(building_Bed.Map) >= 0.5f) return false;
            if (!RestUtility.CanUseBedEver(sleeper, building_Bed.def)) return false;
            if (building_Bed.CompAssignableToPawn.IdeoligionForbids(sleeper)) return false;
            if (!RimpsycheRelationshipSettings.RPR_AllowSlaveJoinInBed && building_Bed.ForSlaves != (sleeper.GuestStatus == GuestStatus.Slave)) return false;
            if (sleeper.Downed && !building_Bed.IsOwner(sleeper)) return false; //A downed joiner gives the bed back
            if (!PartnerOwnsBed(building_Bed, sleeper)) return false; //A join holds while the bed belongs to the sleeper's love partner.
            if (!building_Bed.AnyUnownedSleepingSlot) return false;
            if (!building_Bed.AnyUnoccupiedSleepingSlot && sleeper.CurrentBed() != building_Bed) return false;
            if (building_Bed.IsForbidden(sleeper)) return false;
            return true;
        }
        public static bool PartnerOwnsBed(Building_Bed bed, Pawn sleeper)
        {
            var sleeperPsyche = sleeper.compPsyche();
            List<Pawn> owners = bed.OwnersForReading;
            for (int i = 0; i < owners.Count; i++)
            {
                if (sleeperPsyche != null ? RPR_Utility.LovePartnerRelationExists(sleeperPsyche, owners[i]) : LovePartnerRelationUtility.LovePartnerRelationExists(sleeper, owners[i]))
                    return true;
            }
            return false;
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
            gotoBed.FailOnJoinedBedNoLongerUsable(bedIndex);
            return gotoBed;
        }
        //Laydown toil where non-owner is not kicked out. Same as LayDown but with FailOnJoinedBedNoLongerUsable instead of FailOnBedNoLongerUsable
        public static Toil LayDownAsJoiner(TargetIndex bedOrRestSpotIndex, bool lookForOtherJobs, bool canSleep = true, bool gainRestAndHealth = true)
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
            layDown.FailOnJoinedBedNoLongerUsable(bedOrRestSpotIndex);

            layDown.AddFinishAction(delegate
            {
                Toils_LayDown.FinalizeLayingJob(layDown.actor, ((Building_Bed)layDown.actor.CurJob.GetTarget(bedOrRestSpotIndex).Thing), false);
            });
            return layDown;
        }
        // For joiner ownly
        public static void FailOnJoinedBedNoLongerUsable(this Toil toil, TargetIndex bedIndex)
        {
            toil.FailOn(() => !CanUseRomanceParterBedNow(toil.actor.CurJob.GetTarget(bedIndex).Thing as Building_Bed, toil.actor));
            toil.AddFinishAction(delegate
            {
                Pawn pawn = toil.actor;
                if (!pawn.GetPosture().InBed()) return;
                Building_Bed building_Bed = (Building_Bed)pawn.CurJob.GetTarget(bedIndex).Thing;
                //A joiner given this bed's ownership mid join gets checked as an owner
                bool kickOut = building_Bed.IsOwner(pawn)
                    ? Toils_Bed.BedNoLongerUsable(pawn, building_Bed, pawn.CurJobDef.makeTargetPrisoner)
                    : !CanUseRomanceParterBedNow(building_Bed, pawn);
                if (kickOut) RestUtility.KickOutOfBed(pawn, building_Bed);
            });
        }
        public static void KeepLyingDownOnSharedBed(this JobDriver driver, TargetIndex bedIndex)
        {
            driver.AddFinishAction(delegate (JobCondition condition)
            {
                Pawn pawn = driver.pawn;
                if (driver.job.GetTarget(bedIndex).Thing is not Building_Bed bed) return;
                JobDef layDownJob = GetLyingDownJob(driver.pawn, bed);
                if (layDownJob == null) return;
                if (layDownJob == DefOfRPR.RPR_JoinInBed && condition != JobCondition.Succeeded) return; //A joining restricted to a finished job (failed one may have ended before joining)
                if (!pawn.Drafted) pawn.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(layDownJob, pawn.CurJob.GetTarget(bedIndex)));
            });
        }
        public static JobDef GetLyingDownJob(this Pawn pawn, Building_Bed Bed)
        {
            if (Bed.IsOwner(pawn)) return JobDefOf.LayDown;
            else if (PartnerOwnsBed(Bed, pawn)) return DefOfRPR.RPR_JoinInBed;
            return null;
        }
    }
}
