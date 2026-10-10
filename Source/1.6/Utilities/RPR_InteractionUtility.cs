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
            if (initiator.Faction?.IsPlayer != true || recipient.Faction?.IsPlayer != true) return false;
            return true;
        }
        public static bool CanDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (initiator.lord != null || recipient.lord != null) return false;
            if (initiator.mindState.duty != null || recipient.mindState.duty != null) return false;
            if (ActivitiesOnCoolDown(initiator, recipient)) return false;
            if (!PawnScheduleAlright(initiator) || !PawnScheduleAlright(recipient)) return false;
            if (!PawnCanBeInterrupted(initiator) || !PawnCanBeInterrupted(recipient)) return false;
            if (!PawnHealthyEnough(initiator) || !PawnHealthyEnough(recipient)) return false;
            return true;
        }
        public static bool ActivitiesOnCoolDown(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche == null || reciPsyche == null) return true;
            if (initPsyche.Relationship.TicksSinceLastHangout <= 60000) return true;
            if (reciPsyche.Relationship.TicksSinceLastHangout <= 60000) return true;
            return false;
        }
        public static bool ActivitiesOnCoolDown(CompPsyche initPsyche, CompPsyche reciPsyche)
        {
            if (initPsyche == null || reciPsyche == null) return true;
            if (initPsyche.Relationship.TicksSinceLastHangout <= 60000) return true;
            if (reciPsyche.Relationship.TicksSinceLastHangout <= 60000) return true;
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
            if (timeAssignmentDef == TimeAssignmentDefOf.Joy) return true;
            if (timeAssignmentDef == TimeAssignmentDefOf.Anything) return true;
            return false;
        }
        public static float PawnHangoutScheduleFactor(Pawn pawn)
        {
            TimeAssignmentDef timeAssignmentDef = pawn.timetable?.CurrentAssignment;
            if (timeAssignmentDef == TimeAssignmentDefOf.Joy) return 1f;
            if (timeAssignmentDef == TimeAssignmentDefOf.Anything) return 0.8f;
            return 0f;
        }
        public static bool PawnCanBeInterrupted(Pawn pawn)
        {
            if (pawn.Drafted || pawn.InMentalState) return false;
            if (pawn.jobs?.curJob is Job curJob)
            {
                if (curJob.playerForced) return false;
                if (RimpsycheRelationshipSettings.PermissiveInterruptibleJobs)
                {
                    var workGiverDef = curJob.workGiverDef;
                    if (workGiverDef == null) return true; // Not Doctor or emoergency giver, so gets a pass.
                    if (workGiverDef.emergency) return false;
                    if (workGiverDef.workType == WorkTypeDefOf.Doctor) return false;
                }
                else if (!RelationshipDatabase.InterruptibleJobHashSet.Contains(curJob.def.shortHash))
                {
                    return false;
                }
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
                    return true;
                }
                hangoutCandidates.Remove(chosen);
            }
            hangoutCandidates.Clear();
            Log.Message("TryExecuteHangout could not assing jobs");
            return false;
        }
        private static readonly List<(RPR_MakeoutDef def, float weight)> makeoutCandidates = new();
        public static bool TryExecuteMakeout(Pawn initiator, Pawn recipient)
        {
            makeoutCandidates.Clear();
            foreach (var makeout in DefDatabase<RPR_MakeoutDef>.AllDefsListForReading)
            {
                float weight = Mathf.Max(0f, makeout.Worker.SelectionWeight(initiator, recipient));
                if (weight > 0f) makeoutCandidates.Add((makeout, weight));
            }
            while (makeoutCandidates.Count > 0)
            {
                var chosen = makeoutCandidates.RandomElementByWeight(x => x.weight);
                if (chosen.def.Worker.TryExecute(initiator, recipient))
                {
                    makeoutCandidates.Clear();
                    return true;
                }
                makeoutCandidates.Remove(chosen);
            }
            makeoutCandidates.Clear();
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
                RPR_Utility.MakeLoveFriends(initiator, recipient);
            }
        }
        //TODO: Implement Chance.
        public static float GetMakeoutSuccessChance(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef);
            //MakeoutSuccess only controls null to LoveBuddy
            if (relationDef != null) return 0f;
            // Bondable Highmates always gets success on makeout.
            if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(initiator, recipient))
            {
                if (initiator.IsQuestHelper() || recipient.IsQuestHelper())
                {
                    return 0f;
                }
                return 1f;
            }
            float initRelationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float reciRelationship = Mathf.Min(1.1f, 1f + reciPsyche.Sexuality.GetRelationshipWith(initiator)); //1~1.1
            return 0f; //initRelationship * reciRelationship * GetBaseHangoutSuccesChance(convoScore + flirtedScore);
        }
        public static void ApplyMakeoutRelationshipOutcome(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef);
            if (relationDef == null)
            {
                Log.Message("Become Lovebuddy");
                RPR_Utility.MakeLoveBuddies(initiator, recipient);
            }
        }
        public static void NotifyHangout(Pawn initiator, Pawn recipient)
        {
            var initRelationship = initiator.compPsyche()?.Relationship;
            initRelationship?.Notify_HangoutWith(recipient);
            var reciRelationship = recipient.compPsyche()?.Relationship;
            reciRelationship?.Notify_HangoutWith(initiator);
        }
        public static int TicksSinceLastHangoutWith(Pawn pawn, Pawn partner)
        {
            var relationship = pawn.compPsyche().Relationship;
            if (relationship.LastHangoutTickWith.TryGetValue(partner.thingIDNumber, out int lastTick))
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
                        || RPR_MingleTogether_HangoutWorker.TryStartMingle(initiator, recipient, true);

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
