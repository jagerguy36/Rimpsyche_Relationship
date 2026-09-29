using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_LovinUtility
    {
        //TODOs
        public static bool CanDoLovinNow(Pawn initiator, Pawn recipient)
        {
            if (!PawnCanLoveNow(initiator) || !PawnCanLoveNow(recipient)) return false;
            return true;
        }
        public static bool PawnCanLoveNow(Pawn pawn)
        {
            return pawn.mindState.canLovinTick <= Find.TickManager.TicksGame;
        }
        //Vanilla criteria: pawn should be willing to attempt romance to other pawn
        //?? baseRomSuccessChance > RimPsycheSexualitySettings.minRelAttraction;
        //RJW/Intimacy crietria: willing to engage in their system w/o need consideration.
        public static bool InitiatorWillingForSteamy(Pawn initiator, Pawn recipient)
        {
            return RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient) > 0f;
        }
        public static bool RecipientWillingForSteamy(Pawn initiator, Pawn recipient)
        {
            return RPR_Utility.RomanceWorker.RandomSelectionWeight(recipient, initiator) > 0f;
        }
        public static bool NeedyForMakeout(Pawn pawn, Pawn otherPawn)
        {
            if (NeedyForMakeout(pawn) && NeedyForMakeout(otherPawn)) return true;
            return false;
        }
        public static bool NeedyForMakeout(Pawn pawn)
        {
            if (GetSexNeed(pawn) >= 0.8f) return false;
            return true;
        }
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
        public static float GetSexdrive(Pawn pawn)
        {
            return 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn); //바닐라: Flat hill (0 > 1 > 1 > 0.2) 페널티로만 작용.
        }
        public static bool WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            if (!CanDoLovinNow(pawn, partner)) return false;
            if (!partner.health.capacities.CanBeAwake) return false;
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            //if pawn lovin need is not low enough return false;
            return true;
        }
        public static DirectPawnRelation ExistingMostLikedJoinBedRel(Pawn p, bool allowDead)
        {
            if (!p.RaceProps.IsFlesh)
            {
                return null;
            }

            DirectPawnRelation directPawnRelation = null;
            int num = int.MinValue;
            List<DirectPawnRelation> directRelations = p.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if ((allowDead || !directRelations[i].otherPawn.Dead) && (directRelations[i].def == DefOfRPR.RPR_Date || directRelations[i].def == DefOfRPR.RPR_Lovefriend))
                {
                    int num2 = p.relations.OpinionOf(directRelations[i].otherPawn);
                    if (directPawnRelation == null || num2 > num)
                    {
                        directPawnRelation = directRelations[i];
                        num = num2;
                    }
                }
            }
            return directPawnRelation;
        }
        public static bool CanUseRomanceParterBedNow(Building_Bed building_Bed, Pawn sleeper)
        {
            if (building_Bed == null) return false;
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
        public static void KeepLyingDownJoin(this JobDriver driver, TargetIndex bedIndex)
        {
            driver.AddFinishAction(delegate
            {
                Pawn pawn = driver.pawn;
                if (!pawn.Drafted)
                {
                    pawn.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, pawn.CurJob.GetTarget(bedIndex)));
                }
            });
        }
        public static void AddLovinOutcome(this Toil lovin, TargetIndex PartnerInd)
        {
            lovin.AddFinishAction(delegate
            {
                var pawn = lovin.actor;
                var partner = pawn.CurJob.GetTarget(PartnerInd).Pawn;
                Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
                if ((pawn.health != null && pawn.health.hediffSet != null && pawn.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)) || (partner.health != null && partner.health.hediffSet != null && partner.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)))
                {
                    thought_Memory.moodPowerFactor = 1.5f;
                }
                if (pawn.needs.mood != null)
                {
                    pawn.needs.mood.thoughts.memories.TryGainMemory(thought_Memory, partner);
                }
                Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                HistoryEventDef def = (pawn.relations.DirectRelationExists(PawnRelationDefOf.Spouse, partner) ? HistoryEventDefOf.GotLovin_Spouse : HistoryEventDefOf.GotLovin_NonSpouse);
                Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, pawn.Named(HistoryEventArgsNames.Doer)));
                pawn.mindState.canLovinTick = Find.TickManager.TicksGame + GenerateRandomMinTicksToNextLovin(pawn);
                Log.Message($"{pawn.LabelShort} can lovin tick became: {pawn.mindState.canLovinTick} (+ {pawn.mindState.canLovinTick - Find.TickManager.TicksGame})");
                if (ModsConfig.BiotechActive)
                {
                    Pawn pawn1 = ((pawn.gender == Gender.Male) ? pawn : ((partner.gender == Gender.Male) ? partner : null));
                    Pawn pawn2 = ((pawn.gender == Gender.Female) ? pawn : ((partner.gender == Gender.Female) ? partner : null));
                    if (pawn1 != null && pawn2 != null && Rand.Chance(JobDriver_Lovin.PregnancyChance * PregnancyUtility.PregnancyChanceForPartners(pawn2, pawn1)))
                    {
                        GeneSet inheritedGeneSet = PregnancyUtility.GetInheritedGeneSet(pawn1, pawn2, out bool success);
                        if (success)
                        {
                            Hediff_Pregnant hediff_Pregnant = (Hediff_Pregnant)HediffMaker.MakeHediff(HediffDefOf.PregnantHuman, pawn2);
                            hediff_Pregnant.SetParents(null, pawn1, inheritedGeneSet);
                            pawn2.health.AddHediff(hediff_Pregnant);
                        }
                        else if (PawnUtility.ShouldSendNotificationAbout(pawn1) || PawnUtility.ShouldSendNotificationAbout(pawn2))
                        {
                            Messages.Message("MessagePregnancyFailed".Translate(pawn1.Named("FATHER"), pawn2.Named("MOTHER")) + ": " + "CombinedGenesExceedMetabolismLimits".Translate(), new LookTargets(pawn1, pawn2), MessageTypeDefOf.NegativeEvent);
                        }
                    }
                }
            });
        }
        //Vanilla Code Reference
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
