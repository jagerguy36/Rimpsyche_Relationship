using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_FlirtUtility
    {
        private static InteractionWorker RomanceWorkerInt;
        public static InteractionWorker RomanceWorker
        {
            get
            {
                RomanceWorkerInt ??= new InteractionWorker_RomanceAttempt();
                return RomanceWorkerInt;
            }
        }
        // Adjust Selection Weight so that its opinion factor becomes max at 50
        public static float AdjustSelectionWeightMaxOpinion(float targetMax, float SelectionWeight, float opinion)
        {
            // SelectionWeight = OpinionFactor * OtherRomanceFactors
            // OpinionFactor = (opinion-5f)/95f
            // Filtering out SelectionWeight == 0f means opinion is at least 5.
            if (opinion < targetMax)
                return SelectionWeight * 95f / (targetMax - 5f);
            else
                return SelectionWeight * 95f / (opinion - 5f);
        }
        
        // Adjust Selection Chance so that its opinion factor becomes max at 50
        public static float AdjustSuccessChanceMaxOpinion(float targetMax, float SuccessChance, float opinion)
        {
            // SuccessChance does Clamp01, and Adjustments are only meant to boost at lower opinion.
            // So if it is already 1 (maximum), there is no operation to be done.
            if (SuccessChance >= 1f)
                return 1f;

            // Filtering out SuccessChance == 0f means opinion is at least 5.
            if (opinion < targetMax)
                return Mathf.Clamp01(SuccessChance * 95f / (targetMax - 5f));
            else
                return Mathf.Clamp01(SuccessChance * 95f / (opinion - 5f));
        }
        // Adjust Selection Weight so that its opinion factor becomes max at targetMax
        // Can't do the same for Success Chance because of the clamping
        public static float AdjustSelectionWeightMinMaxOpinion(float targetMin, float targetMax, float SelectionWeight, float opinion)
        {
            if (opinion < targetMax)
                return SelectionWeight * 95f * (opinion - targetMin) / ((opinion - 5f) * (targetMax - targetMin));
            else
                return SelectionWeight * 95f / (opinion - 5f);
        }
        public static float GetSexdrive(Pawn pawn)
        {
            return 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn); //바닐라: Flat hill (0 > 1 > 1 > 0.2) 페널티로만 작용.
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
        public static int GetCrushPawnIdNumber(Pawn pawn)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled != true) return -1;
            var sexuality = compPsyche.Sexuality;
            //Never accessed since save loaded
            if (sexuality.crushEndTick == -1)
            {
                var memories = pawn.needs.mood.thoughts.memories.Memories;
                for (int i = 0; i < memories.Count; i++)
                {
                    Thought_Memory thought_Memory = memories[i];
                    if (thought_Memory.def == DefOfRPR.RPR_Smitten && thought_Memory is Thought_MemorySocial socialThought && !socialThought.otherPawn.Dead)
                    {
                        var ticksLeft = socialThought.DurationTicks - socialThought.age;
                        sexuality.crushEndTick = Find.TickManager.TicksGame + ticksLeft;
                        sexuality.crushPawnIdNumber = socialThought.otherPawn.thingIDNumber;
                        return sexuality.crushPawnIdNumber;
                    }
                }
                //If no memory, then mark the current tick as the end tick.
                sexuality.crushEndTick = Find.TickManager.TicksGame;
                sexuality.crushPawnIdNumber = -1;
                return -1;
            }
            else if (sexuality.crushEndTick > Find.TickManager.TicksGame)
            {
                return sexuality.crushPawnIdNumber;
            }
            return -1;
        }
        public static (float, float, float, float) GetRomanceScores(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche, out PawnRelationDef relationDef, out int convoCount)
        {
            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = GetConvoScore(initiator, recipient, out convoCount);
            float sweetScore = Mathf.Max(0f, convoScore) * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
            float initSteamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            float initSexdrive = GetSexdrive(initiator); //Same as  1/vanillaMtb (* sexdrive)
            //Need should also affect this, so that desperate pawns prefer steamy
            float initNeedFactor = 1f;
            float steamyScore = 5f * initSteamyFactor * initSexdrive * initNeedFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)

            //Relationship
            float relationMult = 1f;
            if (reciPsyche.Sexuality.TryGetRomanticRelationDef(initiator, out relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.2f;
            }
            relationMult *= DevelopingRelationshipPressureFactor(initiator, recipient);

            //Success Chance (Uses recipient's factors)
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float flirtedScore = GetFlirtScore(initiator, recipient);
            float sweetBase = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f))) * reciSweetFactor; //--> 5: 0.375~[0.5]~0.625 | 8: 0.6~[0.8]~1 
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));

            float reciSteamyFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            float steamySuccessChance = GetSteamySuccessChance(initiator, recipient, reciSteamyFactor);
            return (sweetScore, steamyScore, sweetSuccessChance * relationMult, steamySuccessChance * relationMult);
        }
        //Success Chance for Steamy
        //Vanilla: Use baseRomSuccessChance / otherPawn's liberalFactor, sexDrive
        //RJW/Intimacy: use their own system value like need level, their own appraisal in place of "LovinTick etc"
        //RJW/Intimacy: should return 0 for pawns who won't get it on in their own system.
        public static float GetSteamySuccessChance(Pawn initiator, Pawn recipient, float steamyFactor)
        {
            float steamyBase = 0.5f * steamyFactor; //Vanilla NeedFactor fixed to 0.5 (5 convo score equivalent)
            float steamySuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, steamyBase);
            if (steamySuccessChance > 0f)
                steamySuccessChance = AdjustSuccessChanceMaxOpinion(50f, steamySuccessChance, recipient.relations.OpinionOf(initiator));
            return steamySuccessChance;
        }
        public static void GiveMemorySocial(Pawn rejected, Pawn rejecter, ThoughtDef def, float factor = 1f)
        {
            var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(def.ThoughtClass);
            letDownThought.def = def;
            letDownThought.Init();
            if (factor != 1f)
            {
                letDownThought.opinionOffset *=factor;
                letDownThought.durationTicksOverride = (int)(letDownThought.def.durationDays * 60000f * factor);
                letDownThought.moodOffset = (int)(letDownThought.moodOffset * factor);
            }
            Log.Message($"GiveMemorySocial called with {factor}. {letDownThought.opinionOffset} -> {letDownThought.opinionOffset * factor}");
            rejected.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, rejecter);
        }
        public static bool AnyRomanticRelationExists(Pawn first, Pawn second, bool includeLovebuddy = false)
        {
            var directRelations = first.relations.DirectRelations;
            HashSet<int> relationshipHashset;
            if (includeLovebuddy) relationshipHashset = RelationshipDatabase.LoveRelationsHash;
            else relationshipHashset = RelationshipDatabase.NonBuddyLoveRelationsHash;
            for (int i = 0; i < directRelations.Count; i++)
            {
                DirectPawnRelation directPawnRelation = directRelations[i];
                if (directPawnRelation.otherPawn == second && relationshipHashset.Contains(directPawnRelation.def.shortHash))
                {
                    return true;
                }
            }
            return false;
        }
        public static void MakeSweetHearts(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Became Sweethearts", MessageTypeDefOf.NeutralEvent);
            List<DirectPawnRelation> directRelations;
            //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
            if (!HasAvailablePartnerSlot(initiator))
            {
                directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, initiator, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                    }
                }
            }
            if (!HasAvailablePartnerSlot(recipient))
            {
                directRelations = recipient.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, recipient, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                    }
                }
            }
            //Send Notification about cheating
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
        }
        public static void MakeLoveBuddies(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Became Lovebuddies", MessageTypeDefOf.NeutralEvent);
            List<DirectPawnRelation> directRelations;
            //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
            if (!HasAvailablePartnerSlot(initiator))
            {
                directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, initiator, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                    }
                }
            }
            if (!HasAvailablePartnerSlot(recipient))
            {
                directRelations = recipient.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, recipient, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                    }
                }
            }
            //Send Notification about cheating
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
        }
        public static void MakeOfficial(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Became Lovefriends", MessageTypeDefOf.NeutralEvent);
            bool initHadSlot = true;
            bool reciHadSlot = true;
            List<DirectPawnRelation> directRelations;
            //Check if there is no available spots. If so, all committed relationship gets cheated on thoughts. Date gets *0.25 thoughts
            if (!HasAvailablePartnerSlot(initiator))
            {
                initHadSlot = false;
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
            if (!HasAvailablePartnerSlot(recipient))
            {
                reciHadSlot = false;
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
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            //init had one slot that was just filled: cull other non-romantic relationships
            if (initHadSlot && !HasAvailablePartnerSlot(initiator))
            {
                directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directRelations[i].def.shortHash) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        initiator.relations.TryRemoveDirectRelation(directRelations[i].def, directRelations[i].otherPawn);
                    }
                }
            }
            //reci had one slot that was just filled: cull other non-romantic relationships
            if (reciHadSlot && !HasAvailablePartnerSlot(recipient))
            {
                directRelations = recipient.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directRelations[i].def.shortHash) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        recipient.relations.TryRemoveDirectRelation(directRelations[i].def, directRelations[i].otherPawn);
                    }
                }
            }
        }
        //Todo: multiplier for lessen cheated on or make new thought
        public static void TryAddCheaterThought(Pawn pawn, Pawn cheater, float multiplier = 1f)
        {
            if (!pawn.Dead && pawn.needs.mood != null)
            {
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
        public static bool HasAvailablePartnerSlot(Pawn pawn)
        {
            return new HistoryEvent(pawn.GetHistoryEventForLoveRelationCountPlusOne(), pawn.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo();
        }
        // Relationship Pressure.
        // The initiator's pressure is applied during selection chance calculation, deter the interaction itself from firing
        // The recipient's pressure is applied during success chance calculation, makes it unlikely to be successful
        public static float DevelopingRelationshipPressureFactor(Pawn first, Pawn second)
        {
            var directRelations = first.relations.DirectRelations;
            HashSet<int> relationshipHashset = [DefOfRPR.RPR_Date.shortHash,DefOfRPR.RPR_Sweetheart.shortHash,DefOfRPR.RPR_Lovebuddy.shortHash];
            float factorBase = 0f;
            for (int i = 0; i < directRelations.Count; i++)
            {
                DirectPawnRelation directPawnRelation = directRelations[i];
                if (relationshipHashset.Contains(directPawnRelation.def.shortHash))
                {
                    if (directPawnRelation.otherPawn == second) return 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Date) factorBase += 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Sweetheart) factorBase += 0.5f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Lovebuddy) factorBase += 0.2f;
                }
            }
            return 1f / (1f + 3f  * factorBase);
        }
        private static List<DirectPawnRelation> tmpExistingLovePartners = new List<DirectPawnRelation>();
        public static List<DirectPawnRelation> ExistingLovePartners(Pawn pawn, bool allowDead = true)
        {
            tmpExistingLovePartners.Clear();
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed || allowDead))
                {
                    tmpExistingLovePartners.Add(directRelations[i]);
                }
            }
            return tmpExistingLovePartners;
        }


        //TODO
        public static void CleanUpRelationships(Pawn pawn)
        {
            //Check for relationship.
            //Clean up based on the criteria (SH 30 days Date 30 Days, LB last HU 30 days)
            //Criteria controllable in the setting
            return;
        }
        public static float GetConvoScore(Pawn pawn, Pawn otherPawn, out int convoCount)
        {
            var memories = pawn.needs.mood.thoughts.memories.Memories;
            float convoOpinion = 0f;
            convoCount = 0;
            for (int i = 0; i < memories.Count; i++)
            {
                var mem = memories[i];
                if (mem.otherPawn == otherPawn && mem is Thought_MemoryPostDefined mpd)
                {
                    convoOpinion += mpd.opinionOffset;
                    convoCount += 1;
                }
            }
            if (convoCount == 0)
                return 0f;
            return convoOpinion * (0.5f + 0.05f * convoCount) / convoCount;
        }
        public static float GetFlirtScore(Pawn pawn, Pawn otherPawn)
        {
            var memories = pawn.needs.mood.thoughts.memories.Memories;
            float flirtedOpinion = 0f;
            for (int i = 0; i < memories.Count; i++)
            {
                var mem = memories[i];
                if (mem.otherPawn == otherPawn && RelationshipDatabase.FlirtedOpinionThoughtsHash.Contains(mem.def.shortHash) && mem is Thought_MemorySocial ms)
                    flirtedOpinion += ms.opinionOffset;
            }
            return flirtedOpinion * 0.05f;
        }
        public static bool ShouldShutDown(Pawn shutdowner, Pawn courter)
        {
            int count = 0;
            var memories = courter.needs.mood.thoughts.memories.Memories;
            for (int i = 0; i < memories.Count; i++)
            {
                Thought_Memory thought_Memory = memories[i];
                if (thought_Memory.def == ThoughtDefOf.RebuffedMyRomanceAttempt && thought_Memory.otherPawn == shutdowner)
                {
                    count += 1;
                }
            }
            if (count >= 3)
                return true;
            return false;
        }

        public static bool FulfilledRaincheck(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche)
        {
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
            {
                if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true))
                {
                    Log.Message($"{initiator.LabelShort}<->{recipient.LabelShort} consume raincheck");
                    initPsyche.Sexuality.ConsumeRainCheck(recipient);
                    reciPsyche.Sexuality.ConsumeRainCheck(initiator);
                    //TODO: Should Log
                    return true;
                }
                //Raincheck cannot be used now == just normal chance flirt. Continue as usual.
            }
            return false;
        }
        public static void ResolveSuccess(Pawn init, Pawn reci, List<RulePackDef> packs, RulePackDef sentence, InteractionDef logDef)
        {
            packs.Add(sentence);
            GiveMemorySocial(init, reci, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
            GiveMemorySocial(reci, init, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }
        public static void ResolveFizzle(Pawn init, Pawn reci, List<RulePackDef> packs, InteractionDef logDef)
        {
            packs.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedFizzled);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }

        public static void ResolveFailure(Pawn init, Pawn reci, List<RulePackDef> packs, InteractionDef logDef, float severity = 0.5f)
        {
            packs.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
            GiveMemorySocial(init, reci, DefOfRPR.RPR_FlirtedFailed_Initiator, severity);
            GiveMemorySocial(reci, init, DefOfRPR.RPR_FlirtedFailed_Recipient, severity);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }
        /// Start a hangout now, or promise one. Returns the sentence that describes what happened.
        public static RulePackDef TryHangoutOrRaincheck(Pawn init, CompPsyche initPsyche, Pawn reci)
        {
            if (!RPR_InteractionUtility.CanEverDoActivities(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (RPR_InteractionUtility.CanDoActivitiesNow(init, reci) && RPR_InteractionUtility.TryExecuteHangout(init, reci, true))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangout;

            initPsyche.Sexuality.GiveRainCheck(reci);
            return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangoutLater;
        }
        public static RulePackDef TryMakeoutOrGood(Pawn init, Pawn reci)
        {
            if (!RPR_InteractionUtility.CanEverDoActivities(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (!RPR_LovinUtility.NeedyForMakeout(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (!RPR_LovinUtility.RecipientWillingForSteamy(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (RPR_InteractionUtility.CanDoActivitiesNow(init, reci) && RPR_InteractionUtility.TryExecuteMakeout(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHookup;

            return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;
        }
    }
}
