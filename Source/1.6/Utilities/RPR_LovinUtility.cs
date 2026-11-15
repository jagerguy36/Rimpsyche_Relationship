using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_LovinUtility
    {
        //Requirements + either one wants to propose
        public static bool WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            if (!CanHookupNow(pawn, partner)) return false;
            if (!NeedyForHookup(pawn) && !NeedyForHookup(partner)) return false;
            return true;
        }
        //Hard requirements. !Sex mods patch point
        public static bool CanHookupNow(Pawn pawn, Pawn partner, bool joinInBed = false)
        {
            Log.Message($"CanHookupNow called. {pawn.LabelShort} -> {partner.LabelShort}");
            if (!PawnCanLoveNow(pawn) || !PawnCanLoveNow(partner)) return false;
            if (!pawn.health.capacities.CanBeAwake || !partner.health.capacities.CanBeAwake) return false; // JoinInBed does not go through CanDoActivitiesNow (and its PawnHealthyEnough that checks PawnHealthState.Mobile), so we check it here.
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            if (!IdeoAllowsLovin(pawn, partner)) return false;
            return true;
        }
        private static bool PawnCanLoveNow(Pawn pawn)
        {
            return pawn.mindState.canLovinTick <= Find.TickManager.TicksGame;
        }
        //The proposer wants it enough to suggest a hookup. !Sex mods patch point
        public static bool NeedyForHookup(Pawn pawn)
        {
            Log.Message($"NeedyForHookup called. {pawn.LabelShort}");
            return GetSexNeed(pawn) <= 0.5f;
        }
        //The initiator would choose a steamy approach. !Sex mods patch point
        public static bool InitiatorWillingForSteamy(Pawn initiator, Pawn recipient)
        {
            return RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient) > 0f;
        }
        //The recipient is open to a steamy approach. !Sex mods patch point
        public static bool RecipientWillingForSteamy(Pawn initiator, Pawn recipient)
        {
            return RPR_Utility.RomanceWorker.RandomSelectionWeight(recipient, initiator) > 0f;
        }
        public static bool IdeoAllowsLovin(Pawn initiator, Pawn recipient)
        {
            return BedUtility.WillingToShareBed(initiator, recipient);
        }
        //JoinInBed mod compat entrypoint.
        //Start its own job. Start the partner's job first and the joiner's.
        public static bool StartJoinInBedSex(Pawn joiner, Pawn partner, Building_Bed bed)
        {
            return false;
        }
        //Lovin job when there is a JoinInBed pawn
        public static Job JoinedLovinJob(Job lovinJob)
        {
            return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, lovinJob.targetA, lovinJob.targetB);
        }
        // !Sex mods patch point
        public static float GetSexNeed(Pawn pawn)
        {
            //MilestoeHourTick: infinite at age 0, 12H at prime, 60H at old age
            float milestoneHourTick = 12f * LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn) * 2500f;
            float tickDiff = Find.TickManager.TicksGame - pawn.mindState.canLovinTick;
            if (tickDiff <= 0f)
            {
                Log.Message($"GetSexNeed called for Pawn {pawn.LabelShort}: 1 (canlovinTick : {pawn.mindState.canLovinTick})");
                return 1f;
            }
            else
            {
                Log.Message($"GetSexNeed called for Pawn {pawn.LabelShort}: {Mathf.Max(0f, 1f - 0.5f * tickDiff / milestoneHourTick)} (canlovinTick : {pawn.mindState.canLovinTick})");
                return Mathf.Max(0f, 1f - 0.5f * tickDiff / milestoneHourTick);
                // right on canLovinTick --> 1
                // milestoneHourTick past canLovinTick --> 0.5
                // two milestoneHourtick past canLovinTick --> 0
                // This means prime age pawn takes 1 day to deplete the need completely.

            }
        }
        // For Steamy flirt. Small factor. !Sex mods patch point
        public static float SteamyNeedFactor(Pawn pawn) //0.9~1
        {
            return 1f - 0.1f * GetSexNeed(pawn); //Vanilla's synthetic need rests at 0 for pawns who aren't having lovin, so penalty only.
        }
        //Same as  1/vanillaMtb (* sexdrive)
        public static float GetSexdrive(Pawn pawn)
        {
            return 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn); //바닐라: Flat hill (0 > 1 > 1 > 0.2) 페널티로만 작용. Sexuality Module adjusts this
        }
        // For Steamy flirt. Adjusted factor.
        public static float SteamySexdriveFactor(Pawn pawn) //0 ~ [1] ~ 1.25 cap
        {
            var drive = GetSexdrive(pawn);
            return 1.25f * drive / (drive + 0.25f);
        }
        public static float SoftSexdriveFactor(Pawn pawn) //0 ~ [1] ~ 1.25 cap
        {
            var drive = GetSexdrive(pawn);
            return 2f * drive / (drive + 1f);
        }
        private const float SatisfactionDrop = 0.5f;
        public static float DesireFactor(Pawn pawn) //0.5~sexdrive (sd>1) | sexdrive-0.5~sexdrive (0.5~1) | 0~sexdrive (sd<0.5)
        {
            float rawDrive = GetSexdrive(pawn);
            float drive = 2f * rawDrive / (rawDrive + 1f); //For DesireFActor. Adjusted factor.
            float hunger = 1f - GetSexNeed(pawn); // 0 satisfied, 1 starved
            float satisfied = Mathf.Clamp(drive - SatisfactionDrop, 0f, 1f - SatisfactionDrop);
            return Mathf.Lerp(satisfied, drive, hunger);
        }
        private const float ReceptiveDrop = 0.25f;
        public static float ReceptiveFactor(Pawn pawn)
        {
            return ReceptiveFactor(pawn, GetSexdrive(pawn));
        }
        public static float ReceptiveFactor(Pawn pawn, float rawDrive) //Committed partners. 0.75~1 at drive 1
        {
            float drive = 2f * rawDrive / (rawDrive + 1f);
            float hunger = 1f - GetSexNeed(pawn);
            float satisfied = Mathf.Clamp(drive - ReceptiveDrop, 0f, 1f - ReceptiveDrop);
            return Mathf.Lerp(satisfied, drive, hunger);
        }
        public static float JoinInBedReceptiveFactor(Pawn partner)
        {
            return ReceptiveFactor(partner);
        }
        public static bool WantsToJoinInBed(Pawn pawn, out bool sleepOnly)
        {
            sleepOnly = false;
            return NeedyForHookup(pawn);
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
                    bed = otherPawn.CurrentBed();
                    if (bed == null && otherPawn.CurJob?.def == JobDefOf.LayDown)  //On the way to bed
                        bed = otherPawn.CurJob.GetTarget(TargetIndex.A).Thing as Building_Bed;
                    if (bed == null || bed.Medical || !bed.IsOwner(otherPawn) || bed.IsOwner(p)) continue;
                    if (!bed.AnyUnownedSleepingSlot) continue;
                    if (sleepOnly)
                    {
                        if (!IdeoAllowsLovin(p, otherPawn)) continue;
                    }
                    else if (!CanHookupNow(p, otherPawn, joinInBed: true)) continue;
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
            Log.Message($"JoinBed: {p.LabelShort} picked:{(picked == null ? "home" : picked.otherPawn.LabelShort)} totalWeight:{totalWeight}");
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
            if (!building_Bed.AnyUnownedSleepingSlot) return false;
            if (!building_Bed.AnyUnoccupiedSleepingSlot && sleeper.CurrentBed() != building_Bed) return false;
            if (building_Bed.IsForbidden(sleeper)) return false;
            return true;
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
            layDown.FailOnJoinedBedNoLongerUsable(bedOrRestSpotIndex);

            layDown.AddFinishAction(delegate
            {
                Toils_LayDown.FinalizeLayingJob(layDown.actor, ((Building_Bed)layDown.actor.CurJob.GetTarget(bedOrRestSpotIndex).Thing), false);
            });
            return layDown;
        }
        public static void FailOnJoinedBedNoLongerUsable(this Toil toil, TargetIndex bedIndex)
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
        public static void KeepLyingDownJoin(this JobDriver driver, TargetIndex bedIndex)
        {
            driver.AddFinishAction(delegate (JobCondition condition)
            {
                Pawn pawn = driver.pawn;
                if (condition == JobCondition.Succeeded && !pawn.Drafted)
                {
                    pawn.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, pawn.CurJob.GetTarget(bedIndex)));
                }
            });
        }
        //Vanilla Code Reference. Sexuality transpiles this by name.
        public static int GenerateRandomMinTicksToNextLovin(Pawn pawn)
        {
            if (DebugSettings.alwaysDoLovin)
            {
                return 100;
            }

            float num = JobDriver_Lovin.LovinIntervalHoursFromAgeCurve.Evaluate(pawn.ageTracker.AgeBiologicalYearsFloat);
            if (ModsConfig.BiotechActive && pawn.genes != null)
            {
                foreach (Gene item in pawn.genes.GenesListForReading)
                {
                    num *= item.def.lovinMTBFactor;
                }
            }

            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                HediffComp_GiveLovinMTBFactor hediffComp_GiveLovinMTBFactor = hediff.TryGetComp<HediffComp_GiveLovinMTBFactor>();
                if (hediffComp_GiveLovinMTBFactor != null)
                {
                    num *= hediffComp_GiveLovinMTBFactor.Props.lovinMTBFactor;
                }
            }

            num = Rand.Gaussian(num, 0.3f);
            if (num < 0.5f)
            {
                num = 0.5f;
            }

            return (int)(num * 2500f);
        }
    }
}
