using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_FlirtUtility
    {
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
        public static int GetCrushPawnIdNumber(Pawn pawn)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled != true) return -1;
            return GetCrushPawnIdNumber(pawn, compPsyche);
        }
        public static int GetCrushPawnIdNumber(Pawn pawn, CompPsyche compPsyche)
        {
            var relationship = compPsyche.Relationship;
            //Never accessed since save loaded
            if (relationship.crushEndTick == -1)
            {
                var memories = pawn.needs.mood?.thoughts.memories.Memories;
                if (memories == null) return -1;
                for (int i = 0; i < memories.Count; i++)
                {
                    Thought_Memory thought_Memory = memories[i];
                    if (thought_Memory.def == DefOfRPR.RPR_Smitten && thought_Memory is Thought_MemorySocial socialThought && !socialThought.otherPawn.Dead)
                    {
                        var ticksLeft = socialThought.DurationTicks - socialThought.age;
                        relationship.crushEndTick = Find.TickManager.TicksGame + ticksLeft;
                        relationship.crushPawnIdNumber = socialThought.otherPawn.thingIDNumber;
                        return relationship.crushPawnIdNumber;
                    }
                }
                //If no memory, then mark the current tick as the end tick.
                relationship.crushEndTick = Find.TickManager.TicksGame;
                relationship.crushPawnIdNumber = -1;
                return -1;
            }
            else if (relationship.crushEndTick > Find.TickManager.TicksGame)
            {
                return relationship.crushPawnIdNumber;
            }
            return -1;
        }
        private const float CrushScoreFactor = 1.5f;
        // Only counts when pawn's crush is on otherPawn.
        public static float GetCrushScoreOffset(Pawn pawn, Pawn otherPawn)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled != true) return 0f;
            if (GetCrushPawnIdNumber(pawn, compPsyche) != otherPawn.thingIDNumber) return 0f;
            var ticksLeft = compPsyche.Relationship.crushEndTick - Find.TickManager.TicksGame;
            return CrushScoreFactor * Mathf.Clamp01(ticksLeft / (float)DefOfRPR.RPR_Smitten.DurationTicks);
        }

        private const int SuppressTicks = 15000;   // 0.25 day
        private const int RecoveryTicks = 45000;   // 0.75 day
        public static float GetRecencyFactor(int tickSinceLastFlirt)
        {
            if (tickSinceLastFlirt < SuppressTicks) return 0f;
            int tickSinceRecovering = tickSinceLastFlirt - SuppressTicks;
            float recoveryProgress = Mathf.Clamp01(tickSinceRecovering / (float)RecoveryTicks);
            float recency = recoveryProgress * recoveryProgress;
            return recency * recency;
        }

        //=======Steamy/Sweet Score=======

        //[1] General Principle
        //Convo score 5 is the baseline, 8 is the standard, 10 is ideal.

        //[2] Sweet Inclined pawns with rejection
        //Combined factors can nudge sweet~steamy to become *0.51 ~ [1] ~ *1.917.
        //-> With 5 steamyScore, convoScore has to be > 2.55 ~ [5] ~ 9.583 to allow sweet.

        //[3] Extremely steamy inclined pawns will attempt steamy even when convo avg 8
        //With 0 relationship, the sweetScore standard 8 falls short in extremely steamy case.
        //This means even pawns with 8 sweetScore will still first aim to become lovebuddies instead of sweethearts if they are extremely steamy.

        //=============================
        public static (float, float) GetApproachScores(Pawn initiator, CompPsyche initPsyche, Pawn recipient, out int convoCount)
        {
            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float initConvoScore = GetConvoScore(initiator, recipient, out convoCount);
            float sweetScore = Mathf.Max(0f, initConvoScore) * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
            float steamyScore;
            if (!RPR_LovinUtility.IdeoAllowsLovin(initiator, recipient))
                //If Ideo does not allow lovin, their only approach choice is romantic relationship, not quick physical love.
                steamyScore = 0f;
            else if (!RPR_LovinUtility.InitiatorWillingForSteamy(initiator, recipient))
                steamyScore = 0f;
            else
            {
                float initSteamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
                float initSexdrive = RPR_LovinUtility.SteamySexdriveFactor(initiator); //0 ~ [1 at drive 1] ~ 1.25 cap
                float initNeedFactor = RPR_LovinUtility.SteamyNeedFactor(initiator); //Vanilla 0.9~1 | RJW 0.9~1.1
                steamyScore = 5f * initSteamyFactor * initSexdrive * initNeedFactor; // 3.1875~[5]~7.1875 * (sexdrive * needFactor)
            }
            return (sweetScore, steamyScore);
        }
        // Success chance of the chosen approach. uses recipient's factors.
        public static float GetFlirtSuccessChance(Pawn initiator, Pawn recipient, CompPsyche reciPsyche, bool isSweet, out PawnRelationDef relationDef)
        {
            //Relationship
            float relationMult = 1f;
            if (reciPsyche.TryGetRomanticRelationDef(initiator, out relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.2f;
            }
            relationMult *= DevelopingRelationshipPressureFactor(recipient, initiator, 0f);

            //Crush Info
            float crushFactor = 1f;
            int crushId = GetCrushPawnIdNumber(recipient);
            if (crushId != -1)
            {
                if (crushId == initiator.thingIDNumber) crushFactor = 1.1f;
                else crushFactor = 0.5f;
            }

            float reciFlirtedScore = GetFlirtScore(recipient, initiator);
            float scoreOffset = reciFlirtedScore + GetCrushScoreOffset(recipient, initiator); //0~3 + 0~1.5 : 0~4.5
            float successChance;
            if (isSweet)
            {
                float reciSweetOffset = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetReceiveOffset); //-1~1
                float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetReceiveFactor); //0.9~1.1
                float reciConvoScore = GetConvoScore(recipient, initiator, out _);
                float sweetBase = GetBaseSweetSuccesChance(reciConvoScore, reciSweetOffset, scoreOffset) * (reciSweetFactor + 0.05f * reciFlirtedScore); //--> 5: 0~[0.45]~0.975 | 8: 0.6075~[0.72]~1
                successChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
                if (successChance > 0f)
                    successChance = AdjustSuccessChanceMaxOpinion(50f, successChance, recipient.relations.OpinionOf(initiator));
            }
            else
            {
                float reciLiberalFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_LiberalFactor); //0.75~1.25.
                successChance = GetSteamySuccessChance(initiator, recipient, reciLiberalFactor, scoreOffset);
            }
            return Mathf.Clamp01(successChance * relationMult * crushFactor);
        }
        // Flirt Success chance shown in the romance menu and the social tab tooltip.
        public static float OrderedFlirtChance(Pawn initiator, Pawn recipient, float baseChance)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true)
                return InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, baseChance);

            (float sweetScore, float steamyScore) = GetApproachScores(initiator, initPsyche, recipient, out _);
            bool isSweet = steamyScore <= 0f || steamyScore < sweetScore;
            if (!isSweet && !RPR_LovinUtility.RecipientWillingForSteamy(initiator, recipient))
                return 0f;

            float chance = GetFlirtSuccessChance(initiator, recipient, reciPsyche, isSweet, out PawnRelationDef relationDef);
            // Flirt interaction fail line logic. Should keep it synced.
            bool softened = relationDef == DefOfRPR.RPR_Date
                || (relationDef == DefOfRPR.RPR_Sweetheart && isSweet)
                || (relationDef == DefOfRPR.RPR_Lovebuddy && !isSweet)
                || GetCrushPawnIdNumber(recipient) == initiator.thingIDNumber;
            return softened ? 0.5f + 0.5f * chance : chance;
        }
        public static float GetBaseSweetSuccesChance(float score, float reciSweetOffset, float scoreOffset) //--> 5: 0~[0.45]~0.6 | 8: 0.675~[0.72]~0.75 at scoreOffset==0
        {
            return 0.9f * (1f - (1f / Mathf.Max(score - 3f + reciSweetOffset + scoreOffset, 1f)));
        }
        //Success Chance for Steamy
        //Vanilla: Use baseRomSuccessChance w/ otherPawn's liberalFactor, sexDrive, and need factored on the baseline(0.1*score)
        //RJW/Intimacy: use their own system value like need level, their own appraisal in place of "LovinTick etc"
        //RJW/Intimacy: should return 0 for pawns who won't get it on in their own system.
        public static float GetSteamySuccessChance(Pawn initiator, Pawn recipient, float liberalFactor, float scoreOffset)
        {
            float reciSexdrive = RPR_LovinUtility.SteamySexdriveFactor(recipient); //A steamy advance appeals to those with drive.
            float reciNeedFactor = RPR_LovinUtility.SteamyNeedFactor(recipient); //Need's small say, same as the initiator's.
            float steamyBase = 0.1f * (5f + scoreOffset) * liberalFactor * reciSexdrive * reciNeedFactor;
            float steamySuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, steamyBase);
            if (steamySuccessChance > 0f)
                steamySuccessChance = AdjustSuccessChanceMaxOpinion(50f, steamySuccessChance, recipient.relations.OpinionOf(initiator));
            return steamySuccessChance;
        }
        /// <summary>
        /// Relationship Pressure.
        /// The initiator's pressure is applied during selection chance calculation, deter the interaction itself from firing
        /// The recipient's pressure is applied during success chance calculation, makes it unlikely to be successful
        /// </summary>
        /// <param name="first">The pawn whose pressure is being checked.</param>
        /// <param name="second">The pawn that the first pawn is about to woo. Should be ignored for pressure check.</param>
        /// <returns></returns>
        public static float DevelopingRelationshipPressureFactor(Pawn first, Pawn second, float loveBuddyFactor = 0.25f) //Full= 3f, reduced = 0.25f, none = 0f
        {
            //Crush(reduced):init, Flirt(none):init, Flirt SuccessChance(none):reci, LovebuddyFormation(full):both, again at the formation
            var directRelations = first.relations.DirectRelations;
            float factorBase = 0f;
            for (int i = 0; i < directRelations.Count; i++)
            {
                DirectPawnRelation directPawnRelation = directRelations[i];
                if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directPawnRelation.def))
                {
                    if (directPawnRelation.otherPawn == second) return 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Date) factorBase += 9f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Sweetheart) factorBase += 3f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Lovebuddy) factorBase += loveBuddyFactor;
                }
            }
            float focusFactor = 1f;
            var psyche = first.compPsyche();
            if (psyche?.Enabled == true) focusFactor = psyche.Evaluate(RelationshipFormula.RPR_RelationFocusFactor);//0.5 [1] 2
            return 1f / (1f + factorBase * focusFactor);
        }
        public static float GetConvoScore(Pawn pawn, Pawn otherPawn, out int convoCount)
        {
            convoCount = 0;
            var memories = pawn.needs.mood?.thoughts.memories.Memories;
            if (memories == null) return 0f;
            float convoOpinion = 0f;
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
            var memories = pawn.needs.mood?.thoughts.memories.Memories;
            if (memories == null) return 0f;
            float flirtedOpinion = 0f;
            for (int i = 0; i < memories.Count; i++)
            {
                var mem = memories[i];
                if (mem.otherPawn == otherPawn && RelationshipDatabase.FlirtedOpinionThoughtsHash.Contains(mem.def.shortHash) && mem is Thought_MemorySocial ms)
                    flirtedOpinion += ms.opinionOffset;
            }
            return flirtedOpinion * 0.05f; //0~3
        }
        //public static bool ShouldShutDown(Pawn shutdowner, Pawn courter)
        //{
        //    int count = 0;
        //    var memories = courter.needs.mood?.thoughts.memories.Memories;
        //    if (memories == null) return false;
        //    for (int i = 0; i < memories.Count; i++)
        //    {
        //        Thought_Memory thought_Memory = memories[i];
        //        if (thought_Memory.def == ThoughtDefOf.RebuffedMyRomanceAttempt && thought_Memory.otherPawn == shutdowner)
        //        {
        //            count += 1;
        //        }
        //    }
        //    if (count >= 3)
        //        return true;
        //    return false;
        //}
        public static void Notify_Flirted(CompPsyche initPsyche, CompPsyche reciPsyche)
        {
            initPsyche.Relationship.Notify_Flirted();
        }
        public static void ResolveSuccess(Pawn init, Pawn reci, List<RulePackDef> packs, RulePackDef sentence, InteractionDef logDef)
        {
            reci.compPsyche()?.Sexuality.IncrementRelationshipWith(init, 0f);
            packs.Add(sentence);
            RPR_Utility.GiveMemorySocial(init, reci, DefOfRPR.RPR_FlirtedWith_Initiator);
            RPR_Utility.GiveMemorySocial(reci, init, DefOfRPR.RPR_FlirtedWith_Recipient);
            init.compPsyche()?.Sexuality.Notify_RebuffChanged(); //A yes can lift a rebuff
            reci.compPsyche()?.Sexuality.Notify_RebuffChanged();
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }
        public static void ResolveFizzle(Pawn init, Pawn reci, List<RulePackDef> packs, InteractionDef logDef)
        {
            packs.Add(DefOfRPR.Sentence_RimpsycheRelationship_FlirtedFizzled);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }

        public static void ResolveFailure(Pawn init, Pawn reci, List<RulePackDef> packs, InteractionDef logDef, float severity = 1f)
        {
            packs.Add(DefOfRPR.Sentence_RimpsycheRelationship_FlirtedBad);
            RPR_Utility.GiveMemorySocial(init, reci, DefOfRPR.RPR_FlirtedFailed_Initiator, severity);
            init.compPsyche()?.Sexuality.Notify_RebuffChanged(); //New rebuff memory
            RPR_Utility.GiveMemorySocial(reci, init, DefOfRPR.RPR_FlirtedFailed_Recipient, severity);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }
        /// Start a hangout now, or promise one. Returns the sentence that describes what happened.
        public static RulePackDef TryHangoutOrRaincheck(Pawn init, CompPsyche initPsyche, Pawn reci, CompPsyche reciPsyche)
        {
            //Log.Message($"TryHangoutOrRaincheck called. CanEverDoActivities:{RPR_InteractionUtility.CanEverDoActivities(init, reci)} CanHangoutNow:{RPR_InteractionUtility.CanHangoutNow(init, reci)} HasValidRaincheck:{RPR_InteractionUtility.HasValidRaincheck(init, initPsyche, reci, reciPsyche)} | ActivitiesOnCoolDown:{RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche)}");
            if (!RPR_InteractionUtility.CanEverDoActivities(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;

            HangoutKind hangoutKind = RPR_InteractionUtility.RomanticHangoutKind(init, reci);
            if (RPR_InteractionUtility.CanHangoutNow(init, reci) &&
                RPR_InteractionUtility.TryExecuteHangout(init, reci, hangoutKind))
            {
                return hangoutKind == HangoutKind.Date ? DefOfRPR.Sentence_RimpsycheRelationship_FlirtedDate : DefOfRPR.Sentence_RimpsycheRelationship_FlirtedHangout;
            }

            if (RPR_InteractionUtility.HasValidRaincheck(init, initPsyche, reci, reciPsyche))
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;

            //if (RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche))
            //    return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;

            initPsyche.Relationship.GiveRainCheck(reci);
            return hangoutKind == HangoutKind.Date ? DefOfRPR.Sentence_RimpsycheRelationship_FlirtedDateLater : DefOfRPR.Sentence_RimpsycheRelationship_FlirtedHangoutLater;
        }
        public static RulePackDef TryHookupOrGood(Pawn init, CompPsyche initPsyche, Pawn reci, CompPsyche reciPsyche)
        {
            if (!RPR_InteractionUtility.CanEverDoActivities(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;

            if (InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(init, reci) && !RPR_Utility.CanCreateRomanticRelation(init, reci)) //Filter out bondable pawns who can't create Relations shouldn't hookup
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;

            if (RPR_InteractionUtility.CanDoActivitiesNow(init, reci) &&
                RPR_LovinUtility.WantsAndCanDoLovin(init, reci) &&
                Rand.Chance(RPR_LovinUtility.DesireFactor(init)* RPR_LovinUtility.DesireFactor(reci) * (reciPsyche.TryGetRomanticRelationDef(init, out _) ? 1f : reciPsyche.Evaluate(RelationshipFormula.RPR_HookupModestyFactor))) &&
                RPR_InteractionUtility.TryExecuteHookup(init, reci))
            {
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedHookup;
            }

            return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;
        }
    }
}
