using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_InteractionUtility
    {
        public static bool CanEverDoActivities(Pawn initiator, Pawn recipient)
        {
            if (initiator == null || recipient == null || initiator == recipient) return false;
            //Allow Non-player faction 
            //if (initiator.Faction?.IsPlayer != true || recipient.Faction?.IsPlayer != true) return false;
            return true;
        }
        public static bool CanDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (initiator.lord != null || recipient.lord != null) return false;
            if (initiator.mindState.duty != null || recipient.mindState.duty != null) return false;
            if (initiator.Drafted || recipient.Drafted) return false;
            if (initiator.InMentalState || recipient.InMentalState) return false;
            if (ActivitiesOnCoolDown(initiator, recipient)) return false;
            if (!PawnScheduleAlright(initiator) || !PawnScheduleAlright(recipient)) return false;
            if (!PawnDutyAlright(initiator) || !PawnDutyAlright(recipient)) return false;
            if (!PawnCanBeInterrupted(initiator) || !PawnCanBeInterrupted(recipient)) return false;
            if (!PawnHealthyEnough(initiator) || !PawnHealthyEnough(recipient)) return false;
            return true;
        }
        public static void NotifyActivityGiven(CompPsyche initPsyche, CompPsyche reciPsyche)
        {
            if (!initPsyche.TryClaimBusy() || !reciPsyche.TryClaimBusy())
                Log.Error("Invalid Lease");
        }
        public static bool ActivitiesOnCoolDown(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche == null || reciPsyche == null) return true;
            if (initPsyche.Relationship.TicksSinceLastDateHangout <= 60000) return true;
            if (reciPsyche.Relationship.TicksSinceLastDateHangout <= 60000) return true;
            return false;
        }
        public static bool ActivitiesOnCoolDown(CompPsyche initPsyche, CompPsyche reciPsyche)
        {
            if (initPsyche == null || reciPsyche == null) return true;
            if (initPsyche.Relationship.TicksSinceLastDateHangout <= 60000) return true;
            if (reciPsyche.Relationship.TicksSinceLastDateHangout <= 60000) return true;
            return false;
        }
        public static bool CanEverDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (!CanEverDoActivities(initiator, recipient)) return false;
            return CanDoActivitiesNow(initiator, recipient);
        }
        public static bool PawnScheduleAlright(Pawn pawn)
        {
            TimeAssignmentDef timeAssignmentDef = pawn.timetable?.CurrentAssignment;
            if (timeAssignmentDef == null) return true;
            if (timeAssignmentDef == TimeAssignmentDefOf.Joy) return true;
            if (timeAssignmentDef == TimeAssignmentDefOf.Anything) return true;
            return false;
        }
        public static float PawnHangoutScheduleFactor(Pawn pawn)
        {
            TimeAssignmentDef timeAssignmentDef = pawn.timetable?.CurrentAssignment;
            if (timeAssignmentDef == null) return 0.5f;
            if (timeAssignmentDef == TimeAssignmentDefOf.Joy) return 1f;
            if (timeAssignmentDef == TimeAssignmentDefOf.Anything) return 0.8f;
            return 0f;
        }
        public static bool PawnDutyAlright (Pawn pawn)
        {
            var dutyDef = pawn.mindState?.duty?.def;
            if (dutyDef == null) return true;
            if (RelationshipDatabase.UninterruptibleDutyHash.Contains(dutyDef.shortHash)) return false;
            return true;
        }
        public static bool PawnCanBeInterrupted(Pawn pawn)
        {
            if (pawn.jobs?.curJob is Job curJob)
            {
                if (curJob.playerForced) return false;
                var workGiverDef = curJob.workGiverDef;
                if (workGiverDef != null)
                {
                    if (workGiverDef.emergency) return false;
                    if (workGiverDef.workType == WorkTypeDefOf.Doctor) return false;
                    if (workGiverDef.workType == WorkTypeDefOf.Firefighter) return false;
                }
                if (!RelationshipDatabase.InterruptibleJobHashSet.Contains(curJob.def.shortHash)) return false;
            }
            return true;
        }
        private const float PainThreshold = 0.3f;
        private const float BleedThreshold = 0.1f;
        public static bool PawnHealthyEnough(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.Dead || pawn.Dead || pawn.Suspended) return false;
            if (pawn.IsBurning()) return false;
            if (pawn.health?.State != PawnHealthState.Mobile) return false;
            if (pawn.health.hediffSet.BleedRateTotal > BleedThreshold) return false;
            if (pawn.health.hediffSet.PainTotal >= PainThreshold) return false;
            if (HealthAIUtility.ShouldSeekMedicalRest(pawn)) return false;
            return true;
        }
        private static readonly List<(RPR_HangoutDef def, float weight)> hangoutCandidates = new();
        public static bool TryExecuteHangout(Pawn initiator, Pawn recipient, bool isRomantic = false)
        {
            hangoutCandidates.Clear();
            foreach (var hangout in DefDatabase<RPR_HangoutDef>.AllDefsListForReading)
            {
                float weight = Mathf.Max(0f, hangout.Worker.SelectionWeight(initiator, recipient));
                if (weight > 0f) hangoutCandidates.Add((hangout, weight));
            }
            while (hangoutCandidates.Count > 0)
            {
                var chosen = hangoutCandidates.RandomElementByWeight(x => x.weight);
                if (chosen.def.Worker.TryExecute(initiator, recipient, isRomantic))
                {
                    hangoutCandidates.Clear();
                    if (isRomantic)
                        NotifyDate(initiator, recipient);
                    else
                        NotifyHangout(initiator, recipient);
                    return true;
                }
                hangoutCandidates.Remove(chosen);
            }
            hangoutCandidates.Clear();
            Log.Message("TryExecuteHangout could not assing jobs");
            return false;
        }
        private static readonly List<(RPR_HookupDef def, float weight)> hookupCandidates = new();
        public static bool TryExecuteHookup(Pawn initiator, Pawn recipient)
        {
            hookupCandidates.Clear();
            foreach (var hookup in DefDatabase<RPR_HookupDef>.AllDefsListForReading)
            {
                float weight = Mathf.Max(0f, hookup.Worker.SelectionWeight(initiator, recipient));
                if (weight > 0f) hookupCandidates.Add((hookup, weight));
            }
            while (hookupCandidates.Count > 0)
            {
                var chosen = hookupCandidates.RandomElementByWeight(x => x.weight);
                if (chosen.def.Worker.TryExecute(initiator, recipient))
                {
                    hookupCandidates.Clear();
                    return true;
                }
                hookupCandidates.Remove(chosen);
            }
            hookupCandidates.Clear();
            return false;
        }
        public const int DateDurationTick = 5 * 60000; //Dates to Lovefriend typically takes a month to reach.
        public static float GetHangoutSuccessChance(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(initiator, recipient)) return 1f;
            
            float convoScore = RPR_FlirtUtility.GetConvoScore(initiator, recipient, out _);

            //If they are dating: Make Official interaction chance
            initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef);
            if (relationDef == DefOfRPR.RPR_Date)
            {
                List<DirectPawnRelation> directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (directRelations[i].def == DefOfRPR.RPR_Date && directRelations[i].otherPawn == recipient)
                    {
                        int datedTick = Find.TickManager.TicksGame - directRelations[i].startTicks;
                        float datedPeriodFactor = datedTick / (float)DateDurationTick; 
                        Log.Message($"Hangout Chance case for Dates. Dated for {datedTick / 60000:F2} days.");
                        return datedPeriodFactor * GetBaseHangoutSuccesChance(convoScore);
                    }
                }
            }

            //Else
            float flirtedScore = RPR_FlirtUtility.GetFlirtScore(initiator, recipient);
            float initRelationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float reciRelationship = Mathf.Min(1.1f, 1f + reciPsyche.Sexuality.GetRelationshipWith(initiator)); //1~1.1
            return initRelationship * reciRelationship * GetBaseHangoutSuccesChance(convoScore + flirtedScore);
        }
        public static float GetBaseHangoutSuccesChance(float score)
        {
            return 0.9f * (1f - (2f / (Mathf.Max(score, 3f) - 1f)));
        }
        public static void ApplySuccessfulHangoutRelationshipOutcome(Pawn initiator, Pawn recipient)
        {
            Log.Message("ApplySuccessfulHangoutRelationshipOutcome");
            if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(initiator, recipient))
            {
                if (initiator.IsQuestHelper() || recipient.IsQuestHelper())
                {
                    return;
                }
                RPR_Utility.BondAndBecomeLovers(initiator, recipient, true);
                return;
            }
            var initPsyche = initiator.compPsyche();
            initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef);
            Log.Message($"relationDef: {relationDef?.defName}");
            //Progress relationsihp
            if (relationDef == null)
            {
                Log.Message("relationDef null case");
                RPR_Utility.MakeSweetHearts(initiator, recipient);
            }
            else if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                Log.Message("relationDef sweetheart case");
                RPR_Utility.MakeDates(initiator, recipient);
            }
            else if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                Log.Message("relationDef lovebuddy case");
                RPR_Utility.MakeDates(initiator, recipient);
            }
            else if (relationDef == DefOfRPR.RPR_Date)
            {
                Log.Message("relationDef dating case");
                RPR_Utility.MakeLoveFriendsFromDate(initiator, recipient);
            }
        }
        //TODO: Review
        public static float GetBecomeLoveBuddyAfterHookupChance(Pawn initiator, Pawn recipient)
        {
            Log.Message("GetBecomeLoveBuddyAfterHookupChance called");
            //Psychic bonding pawns should not reach here.
            if (!RPR_Utility.CanCreateRomanticRelation(initiator, recipient)) return 0f;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef);
            //Only null -> LoveBuddy progression is possible.
            if (relationDef != null) return 0f;
            float initRelationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float reciRelationship = Mathf.Min(1.1f, 1f + reciPsyche.Sexuality.GetRelationshipWith(initiator)); //1~1.1
            float initOpinionFactor = Mathf.InverseLerp(0, 40, initiator.relations.OpinionOf(recipient));
            float reciOpinionFactor = Mathf.InverseLerp(0, 40, recipient.relations.OpinionOf(initiator));
            float initLovinMemoryFactor = 0;
            float reciLovinMemoryFactor = 0;
            var initMemories = initiator.needs.mood.thoughts.memories.Memories;
            for (int i = 0; i < initMemories.Count; i++)
            {
                var mem = initMemories[i];
                if (mem.otherPawn == recipient && mem.def == ThoughtDefOf.GotSomeLovin)
                    initLovinMemoryFactor += mem.age / (float)mem.DurationTicks;
            }
            var reciMemories = recipient.needs.mood.thoughts.memories.Memories;
            for (int i = 0; i < reciMemories.Count; i++)
            {
                var mem = reciMemories[i];
                if (mem.otherPawn == initiator && mem.def == ThoughtDefOf.GotSomeLovin)
                    reciLovinMemoryFactor += mem.age / (float)mem.DurationTicks;
            }
            return initOpinionFactor * reciOpinionFactor * (0.1f + 0.1f * (initLovinMemoryFactor + reciLovinMemoryFactor)) * initRelationship * reciRelationship;
        }
        public static void NotifyHangout(Pawn initiator, Pawn recipient)
        {
            var initRelationship = initiator.compPsyche()?.Relationship;
            initRelationship?.Notify_Hangout();
            var reciRelationship = recipient.compPsyche()?.Relationship;
            reciRelationship?.Notify_Hangout();
        }
        public static void NotifyDate(Pawn initiator, Pawn recipient)
        {
            var initRelationship = initiator.compPsyche()?.Relationship;
            initRelationship?.Notify_DateWith(recipient);
            var reciRelationship = recipient.compPsyche()?.Relationship;
            reciRelationship?.Notify_DateWith(initiator);
        }
        public static int TicksSinceLastDateWith(Pawn pawn, Pawn partner)
        {
            var relationship = pawn.compPsyche().Relationship;
            if (relationship.LastDateTickWith.TryGetValue(partner.thingIDNumber, out int lastTick))
                return Mathf.Max(0, Find.TickManager.TicksGame - lastTick);
            return int.MaxValue;
        }
        public const int RainCheckValidTick = 5 * 60000; //A raincheck holds for 5 days
        public static bool HasValidRaincheck(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche)
        {
            if (initPsyche.Relationship.HasValidRainCheck(recipient) || reciPsyche.Relationship.HasValidRainCheck(initiator)) return true;
            return false;
        }
        public static bool TryRedeemRaincheck(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche, List<RulePackDef> packs)
        {
            if (!HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche)) return false;
            if (!CanEverDoActivitiesNow(initiator, recipient)) return false;

            bool started = TryExecuteHangout(initiator, recipient, true)
                        || RPR_MingleDate_HangoutWorker.TryStartMingle(initiator, recipient, true);

            // The promise resolves here either way: kept, or proven impossible.
            initPsyche.Relationship.ConsumeRainCheck(recipient);
            reciPsyche.Relationship.ConsumeRainCheck(initiator);

            if (started)
            {
                Find.PlayLog.Add(new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Raincheck, initiator, recipient, packs));
            }
            else if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                Messages.Message("RPR_MingleFailed".Translate(initiator.Named("PAWN1"), recipient.Named("PAWN2")),
                    new LookTargets(initiator, recipient), MessageTypeDefOf.NeutralEvent, historical: false);
            }

            return true;
        }
    }
}
