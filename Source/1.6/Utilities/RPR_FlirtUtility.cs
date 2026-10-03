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
        private const float CrushScoreFactor = 1.5f;
        private const float CrushThoughtDurationTicks = 900000f;//Quadrum
        public static float GetCrushScoreOffset(Pawn pawn)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled != true) return 0f;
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
                        float tickPCT = Mathf.Clamp01(ticksLeft / CrushThoughtDurationTicks);
                        return CrushScoreFactor * tickPCT;
                    }
                }
                //If no memory, then mark the current tick as the end tick.
                sexuality.crushEndTick = Find.TickManager.TicksGame;
                sexuality.crushPawnIdNumber = -1;
                return 0f;
            }
            else if (sexuality.crushEndTick > Find.TickManager.TicksGame)
            {
                var ticksLeft = sexuality.crushEndTick - Find.TickManager.TicksGame;
                float tickPCT = Mathf.Clamp01(ticksLeft / CrushThoughtDurationTicks);
                return CrushScoreFactor * tickPCT;
            }
            return 0f;
        }

        private const int SuppressTicks = 15000;   // 0.25 day
        private const float SuppressedFloor = 0.05f;
        private const int RecoveryTicks = 45000;   // 0.75 day
        public static float GetRecencyFactor(int tickSinceLastFlirt)
        {
            int tickSinceRecovering = tickSinceLastFlirt - SuppressTicks;
            return Mathf.Lerp(SuppressedFloor, 1f, tickSinceRecovering / (float)RecoveryTicks);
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
        public static (float, float, float, float) GetRomanceScores(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche, out PawnRelationDef relationDef, out int convoCount)
        {
            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float initConvoScore = GetConvoScore(initiator, recipient, out convoCount);
            float sweetScore = Mathf.Max(0f, initConvoScore) * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
            float initSteamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            float initSexdrive = RPR_LovinUtility.GetSexdrive(initiator); //Same as  1/vanillaMtb (* sexdrive)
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

            //Crush Info
            float crushFactor = 1f;
            int crushId = GetCrushPawnIdNumber(recipient);
            if (crushId != -1)
            {
                if (crushId == initiator.thingIDNumber) crushFactor = 1.1f;
                else crushFactor = 0.5f;
            }

            //Success Chance (Uses recipient's factors)
            //Sweet
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float reciFlirtedScore = GetFlirtScore(recipient, initiator);
            float reciCrushOffset = GetCrushScoreOffset(recipient);
            float reciConvoScore = GetConvoScore(recipient, initiator, out _);
            float sweetBase = GetBaseSweetSuccesChance(reciConvoScore + reciFlirtedScore + reciCrushOffset) * reciSweetFactor; //--> 5: 0.375~[0.5]~0.625 | 8: 0.6~[0.8]~1 
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));
            
            //Steamy
            float reciSteamyFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            float steamySuccessChance = GetSteamySuccessChance(initiator, recipient, reciSteamyFactor, reciFlirtedScore, reciCrushOffset);
            Log.Message($"SCORES: relationMult:{relationMult} reciSweetFactor:{reciSweetFactor} reciConvoScore:{reciConvoScore} reciFlirtedScore:{reciFlirtedScore} sweetBase:{sweetBase} reciSteamyFactor:{reciSteamyFactor} steamySuccessChance:{steamySuccessChance} relationMult:{relationMult} crushFactor:{crushFactor}");
            return (sweetScore, steamyScore, Mathf.Clamp01(sweetSuccessChance * relationMult * crushFactor), Mathf.Clamp01(steamySuccessChance * relationMult * crushFactor));
        }
        public static float GetBaseSweetSuccesChance(float score)
        {
            return 0.9f * (1f - (1f / Mathf.Max(score, 1f)));
        }
        //Success Chance for Steamy
        //Vanilla: Use baseRomSuccessChance / otherPawn's liberalFactor, sexDrive
        //RJW/Intimacy: use their own system value like need level, their own appraisal in place of "LovinTick etc"
        //RJW/Intimacy: should return 0 for pawns who won't get it on in their own system.
        public static float GetSteamySuccessChance(Pawn initiator, Pawn recipient, float steamyFactor, float flirtedScore, float crushOffset)
        {
            float steamyBase = 0.1f * (5f + flirtedScore + crushOffset) * steamyFactor; //Vanilla NeedFactor fixed to 0.5 (5 convo score equivalent)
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
        public static float DevelopingRelationshipPressureFactor(Pawn first, Pawn second)
        {
            var directRelations = first.relations.DirectRelations;
            float factorBase = 0f;
            for (int i = 0; i < directRelations.Count; i++)
            {
                DirectPawnRelation directPawnRelation = directRelations[i];
                if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directPawnRelation.def))
                {
                    if (directPawnRelation.otherPawn == second) return 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Date) factorBase += 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Sweetheart) factorBase += 0.5f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Lovebuddy) factorBase += 0.2f;
                }
            }
            return 1f / (1f + 3f  * factorBase);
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
        public static bool TryRedeemRaincheck(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche, List<RulePackDef> packs)
        {
            if (!RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche)) return false;
            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient)) return false;

            bool started = RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true)
                        || RPR_MingleTogether_HangoutWorker.TryStartMingle(initiator, recipient, true);

            // The promise resolves here either way: kept, or proven impossible.
            initPsyche.Sexuality.ConsumeRainCheck(recipient);
            reciPsyche.Sexuality.ConsumeRainCheck(initiator);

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
        public static void Notify_Flirted(CompPsyche initPsyche, CompPsyche reciPsyche)
        {
            initPsyche.Sexuality.Notify_Flirted();
            reciPsyche.Sexuality.Notify_Flirted();
        }
        public static void ResolveSuccess(Pawn init, Pawn reci, List<RulePackDef> packs, RulePackDef sentence, InteractionDef logDef)
        {
            packs.Add(sentence);
            RPR_Utility.GiveMemorySocial(init, reci, DefOfRPR.RPR_FlirtedWith_Initiator);
            RPR_Utility.GiveMemorySocial(reci, init, DefOfRPR.RPR_FlirtedWith_Recipient);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }
        public static void ResolveFizzle(Pawn init, Pawn reci, List<RulePackDef> packs, InteractionDef logDef)
        {
            packs.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedFizzled);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }

        public static void ResolveFailure(Pawn init, Pawn reci, List<RulePackDef> packs, InteractionDef logDef, float severity = 1f)
        {
            packs.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
            RPR_Utility.GiveMemorySocial(init, reci, DefOfRPR.RPR_FlirtedFailed_Initiator, severity);
            RPR_Utility.GiveMemorySocial(reci, init, DefOfRPR.RPR_FlirtedFailed_Recipient, severity);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, init, reci, packs));
        }
        /// Start a hangout now, or promise one. Returns the sentence that describes what happened.
        public static RulePackDef TryHangoutOrRaincheck(Pawn init, CompPsyche initPsyche, Pawn reci, CompPsyche reciPsyche)
        {
            Log.Message($"TryHangoutOrRaincheck called. CanEverDoActivities:{RPR_InteractionUtility.CanEverDoActivities(init, reci)} CanDoActivitiesNow:{RPR_InteractionUtility.CanDoActivitiesNow(init, reci)} HasValidRaincheck:{RPR_InteractionUtility.HasValidRaincheck(init, initPsyche, reci, reciPsyche)} | ActivitiesOnCoolDown:{RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche)}");
            if (!RPR_InteractionUtility.CanEverDoActivities(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (RPR_InteractionUtility.CanDoActivitiesNow(init, reci) &&
                RPR_InteractionUtility.TryExecuteHangout(init, reci, true))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangout;

            if (RPR_InteractionUtility.HasValidRaincheck(init, initPsyche, reci, reciPsyche))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            initPsyche.Sexuality.GiveRainCheck(reci);
            return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangoutLater;
        }
        public static RulePackDef TryMakeoutOrGood(Pawn init, Pawn reci)
        {
            if (!RPR_InteractionUtility.CanEverDoActivities(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            if (RPR_InteractionUtility.CanDoActivitiesNow(init, reci) &&
                RPR_LovinUtility.NeedyForMakeout(init, reci) &&
                RPR_InteractionUtility.TryExecuteMakeout(init, reci))
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHookup;

            return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;
        }
    }
}
