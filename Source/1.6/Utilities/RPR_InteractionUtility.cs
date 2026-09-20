using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_InteractionUtility
    {
        public const int RainCheckValidTick = 5 * 60000; //A raincheck holds for 5 days
        public const float HangoutBaseConstant = 1f;
        public static float GetHangoutSuccessChance(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            //convoScore after Hangout
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out _);
            float flirtedScore = RelationUtility.GetFlirtScore(initiator, recipient);
            float baseChance = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f)));
            //InitChance
            float initRelationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float reciRelationship = Mathf.Min(1.1f, 1f + reciPsyche.Sexuality.GetRelationshipWith(initiator)); //1~1.1
            return HangoutBaseConstant * initRelationship * reciRelationship * baseChance;
        }
        public static bool HasValidRaincheck(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche)
        {
            var curTick = Find.TickManager.TicksGame;
            var lastValidRaincheckTick = curTick - RainCheckValidTick;
            var initHasValidRaincheck = lastValidRaincheckTick < initPsyche.Sexuality.TryGetRainCheck(recipient);
            if (initHasValidRaincheck) return true;
            var reciHasValidRaincheck = lastValidRaincheckTick < reciPsyche.Sexuality.TryGetRainCheck(initiator);
            if (reciHasValidRaincheck) return true;
            return false;
        }
        public static bool CanEverDoActivities(Pawn initiator, Pawn recipient)
        {
            if (initiator == null || recipient == null || initiator == recipient) return false;
            if (initiator.Faction?.IsPlayer != true || recipient.Faction?.IsPlayer != true) return false;
            return true;
        }
        public static bool CanDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (initiator.lord != null || recipient.lord != null) return false;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche == null || reciPsyche == null) return false;
            var curTick = Find.TickManager.TicksGame;
            if (curTick < initPsyche.Sexuality.canActivityTick) return false;
            if (curTick < reciPsyche.Sexuality.canActivityTick) return false;
            if (initiator.mindState?.duty?.def == DutyDefOf.TravelOrLeave || recipient.mindState?.duty?.def == DutyDefOf.TravelOrLeave) return false;
            if (!PawnCanBeInterrupted(initiator) || !PawnCanBeInterrupted(recipient)) return false;
            if (!PawnHealthyEnough(initiator) || !PawnHealthyEnough(recipient)) return false;
            return true;
        }
        public static bool CanEverDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (!CanEverDoActivities(initiator, recipient)) return false;
            return CanDoActivitiesNow(initiator, recipient);
        }
        public static bool PawnCanBeInterrupted(Pawn pawn)
        {
            if (pawn.Drafted || pawn.InMentalState) return false;
            if (pawn.jobs?.curJob is Job curJob)
            {
                if (curJob.playerForced || !RelationshipDatabase.InterruptibleJobHashSet.Contains(curJob.def.shortHash)) return false;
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
        public static bool WouldHookUp(Pawn pawn, Pawn otherPawn)
        {
            return true;
        }
        public static bool CanDoLovinNow(Pawn initiator, Pawn recipient)
        {
            if (!PawnCanLoveNow(initiator) || !PawnCanLoveNow(recipient)) return false;
            return true;
        }
        public static bool PawnCanLoveNow(Pawn pawn)
        {
            return true;
        }
        private static readonly List<(RPR_HangoutDef def, float weight)> hangoutCandidates = new();
        public static bool TryExecuteHangout(Pawn initiator, Pawn recipient, bool isRomantic = false, bool isDate = false)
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
        public static void TryAddCheaterThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs.mood != null)
            {
                //TODO: Make a new cheated on thought or adjust it before gaining
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
        }
        public static void TryAddDisappointedThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs.mood != null)
            {
                //TODO: Make a new cheated on thought or adjust it before gaining
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
        }
        public static void ApplySuccessfulHangoutRelationshipOutcome(Pawn initiator, Pawn recipient)
        {
            Log.Message("ApplySuccessfulHangoutRelationshipOutcome");
            var initPsyche = initiator.compPsyche();
            initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef);
            if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            }
            //Add sweetheart or date relationship
            else if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            }
            else if (relationDef == null)
            {
                Messages.Message("Became Sweethearts", MessageTypeDefOf.NeutralEvent);
                List<DirectPawnRelation> directRelations;
                //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
                if (new HistoryEvent(initiator.GetHistoryEventForLoveRelationCountPlusOne(), initiator.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                {
                    directRelations = initiator.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddCheaterThought(directRelations[i].otherPawn, initiator);
                        }
                        else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                        }
                    }
                }
                if (new HistoryEvent(recipient.GetHistoryEventForLoveRelationCountPlusOne(), recipient.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                {
                    directRelations = recipient.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddCheaterThought(directRelations[i].otherPawn, recipient);
                        }
                        else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                        }
                    }
                }
                //Send Notification about cheating
                initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
            }
        }
        public static void ApplyMakeoutRelationshipOutcome(Pawn Initiator, Pawn Recipient)
        {
            var initPsyche = Initiator.compPsyche();
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(Recipient, out var relationDef) && relationDef != DefOfRPR.RPR_Sweetheart)
                return;

            if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                Log.Message("Become Lovebuddy or Dates");
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                Initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, Recipient);
                Initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, Recipient);
            }
            else if (Rand.Value < 1f)// RelationUtility.GetHookupSuccessChance(Initiator, Recipient)
            {
                Log.Message("Become Lovebuddy or Dates");
                Messages.Message("Became Lovebuddies", MessageTypeDefOf.NeutralEvent);
                List<DirectPawnRelation> directRelations;
                //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
                if (new HistoryEvent(Initiator.GetHistoryEventForLoveRelationCountPlusOne(), Initiator.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                {
                    directRelations = Initiator.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddCheaterThought(directRelations[i].otherPawn, Initiator);
                        }
                        else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddDisappointedThought(directRelations[i].otherPawn, Initiator);
                        }
                    }
                }
                if (new HistoryEvent(Recipient.GetHistoryEventForLoveRelationCountPlusOne(), Recipient.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                {
                    directRelations = Recipient.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddCheaterThought(directRelations[i].otherPawn, Recipient);
                        }
                        else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddDisappointedThought(directRelations[i].otherPawn, Recipient);
                        }
                    }
                }
                //Send Notification about cheating
                Initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, Recipient);
                Initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovebuddy, Recipient);
            }
        }
    }
}
