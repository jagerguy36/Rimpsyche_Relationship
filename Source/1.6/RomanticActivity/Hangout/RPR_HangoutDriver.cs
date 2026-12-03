using RimWorld;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    //Assume Psyche.Enabled check is already done.
    public abstract class RPR_HangoutDriver : RPR_BaseRelationJobDriver
    {
        public int convoCount;
        protected virtual RPR_HangoutDef HangoutDef => null;
        public TaleDef TaleDef => HangoutDef?.taleDef;
        public RPR_HangoutDriver PartnerHangoutDriver => Partner?.jobs?.curDriver is RPR_HangoutDriver driver && driver.Partner == pawn ? driver : null;
        public int TotalConvoCount => convoCount + PartnerHangoutDriver.convoCount;
        protected const int BaseNonRomanticChatIntervalTicks = 1000;
        protected const int BaseRomanticChatIntervalTicks = 600;
        protected float chatIntervalTicks = 1000f;
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddFinishAction((condition) => {
                var pawnPsyche = pawn.compPsyche();
                pawnPsyche?.ReleaseBusy();
                if (condition != JobCondition.Succeeded && PartnerDriver != null)
                    PartnerDriver.partnerJobKilled = true;
                if (ActivityStarted)
                {
                    //Record the date/hangout for this pawn. each driver records its own side
                    var relationship = pawnPsyche?.Relationship;
                    if (isRomantic) relationship?.Notify_DateWith(Partner);
                    else relationship?.Notify_Hangout();
                    HangoutTimeSpent(pawn, Partner, Mathf.Clamp01((Find.TickManager.TicksGame - activityStartTick) / (float)durationTicks), isRomantic);
                }
            });
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOn(() => ShouldBeCalledOff());
            this.AddEndCondition(() =>
            {
                if (ActivityElapsed)
                {
                    if (outcomeHandled)
                        return JobCondition.Succeeded;
                    ApplyOutcome();
                    outcomeHandled = true;
                    var partnerDriver = PartnerDriver;
                    if (PartnerDriver != null)
                    {
                        partnerDriver.outcomeHandled = outcomeHandled;
                    }
                    if (!isRomantic || !GoToHookup(out bool partnerSuggests))
                    {
                        partnerDriver?.EndJobWith(JobCondition.Succeeded);
                        return JobCondition.Succeeded;
                    }
                    if (!StartMakeoutJobs(partnerSuggests ? Partner : pawn, partnerSuggests ? pawn : Partner))
                    {
                        partnerDriver?.EndJobWith(JobCondition.Succeeded);
                        return JobCondition.Succeeded;
                    }
                    partnerDriver?.EndJobWith(JobCondition.Succeeded);
                    return JobCondition.Succeeded;
                }
                return JobCondition.Ongoing;
            });
            SetupConditions();
            foreach (Toil toil in MakeActivityToils()) yield return toil;
        }
        //Compat patch point. Each pawn's driver calls it when a hangout ends after it started.
        //share: elapsed part of the hangout (1 = full).
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void HangoutTimeSpent(Pawn pawn, Pawn partner, float share, bool isRomantic) { }
        public bool StartMakeoutJobs(Pawn initiator, Pawn recipient)
        {
            return RPR_Hookup_LovinWorker.TryStartHookup(initiator, recipient, true);
        }
        protected Toil MakeInitChatIntervalToil()
        {
            Toil toil = Toils_General.DoAtomic(delegate
            {
                InitChatInterval();
            });
            return toil;
        }
        protected void InitChatInterval()
        {
            var compPsyche = pawn.compPsyche();
            float baseIntervalTicks = BaseNonRomanticChatIntervalTicks;
            if (isRomantic) baseIntervalTicks = BaseRomanticChatIntervalTicks;
            chatIntervalTicks = baseIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
            Log.Message($"{pawn.LabelShort} chatIntervalTicks: {chatIntervalTicks}");
        }
        protected Toil MakeSocializeToil(IntVec3 faceSpot)
        {
            Toil toil = ToilMaker.MakeToil("RPR_DateSocialize");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.tickIntervalAction = delegate (int delta)
            {
                if (faceSpot.IsValid) pawn.rotationTracker.FaceCell(faceSpot);
                else pawn.rotationTracker.FaceTarget(Partner);
                pawn.GainComfortFromCellIfPossible(delta);
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                {
                    Log.Message($"{pawn.LabelShort} called MTB with chatIntervalTicks: {chatIntervalTicks}");
                    pawn.interactions.TryInteractWith(Partner, DefOfRimpsyche.Rimpsyche_StartConversation);
                }
            };
            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
        protected void RecordInteraction(int initStage, int reciStage, RulePackDef closingPack = null)
        {
            if (skipLog) return;
            //if (TaleDef != null)
            //{
            //    TaleRecorder.RecordTale(TaleDef, pawn, Partner);
            //}
            if (HangoutDef != null)
            {
                RulePackDef reactionPack;
                if (isRomantic)
                {
                    if (pawn.compPsyche().TryGetRomanticRelationDef(Partner, out var relationDef) && RelationshipDatabase.CommittedRelationsHash.Contains(relationDef))
                        reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_CoupleReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_CoupleReaction;
                    else
                        reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_RomanticReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_RomanticReaction;
                }
                else reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_FriendlyReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_FriendlyReaction;
                List<RulePackDef> sentencePacks = new List<RulePackDef> { reactionPack };
                if (closingPack != null) sentencePacks.Add(closingPack);
                LogEntry_RPR_HangoutLog entry = new LogEntry_RPR_HangoutLog(HangoutDef, pawn, Partner, activityName, isRomantic, initStage, reciStage, sentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        private const float ProgressMeanScore = 3f;
        protected override void ApplyOutcome()
        {
            Log.Message($"RPR_HangoutDriver of {pawn.LabelShort} Entered ApplyOutcome");
            var partnerDriver = PartnerDriver;
            if (partnerDriver == null) return; //Interrupt job;
            Log.Message($"RPR_HangoutDriver of {pawn.LabelShort} Applying outcome. InitScore:{score} | ReciScore: {partnerDriver.score} | TotalConvoCount:{TotalConvoCount}");
            float pawnScore = score;
            float partnerScore = partnerDriver.score;
            int totalCount = TotalConvoCount;
            int initStage;
            int reciStage;
            ThoughtDef thoughtDefToGive;
            if (isRomantic)
            {
                initStage = StageFor(pawnScore, totalCount);
                reciStage = StageFor(partnerScore, totalCount);
                thoughtDefToGive = DefOfRPR.RPR_HadDate;
            }
            else
            {
                initStage = FriendlyStageFor(pawnScore, totalCount);
                reciStage = FriendlyStageFor(partnerScore, totalCount);
                thoughtDefToGive = DefOfRPR.RPR_HadFriendlyHangout;
            }
            RulePackDef closingPack = null;
            DirectPawnRelation calledOffRel = null;
            bool progress = false;
            bool isBonding = false;
            PawnRelationDef progressFrom = null;
            if (isRomantic) //Non-romantic hangouts can't call off or progress the relationship.
            {
                pawn.compPsyche().TryGetRomanticRelationDef(Partner, out var relationDef);
                //Call off progression.
                if ((initStage <= 2 || reciStage <= 2) && (relationDef == DefOfRPR.RPR_Sweetheart || relationDef == DefOfRPR.RPR_Date))
                {
                    //"better off as friends"
                    if (initStage <= 2 && Rand.Chance(CallOffChance(pawn, Partner, initStage)))
                    {
                        closingPack = pawn.relations.OpinionOf(Partner) - relationDef.opinionOffset > Pawn_RelationsTracker.FriendOpinionThreshold
                            ? DefOfRPR.Sentence_RimpsycheRelationship_StayFriendsInitiator
                            : DefOfRPR.Sentence_RimpsycheRelationship_CalledOffInitiator;
                    }
                    else if (reciStage <= 2 && Rand.Chance(CallOffChance(Partner, pawn, reciStage)))
                    {
                        closingPack = Partner.relations.OpinionOf(pawn) - relationDef.opinionOffset > Pawn_RelationsTracker.FriendOpinionThreshold
                            ? DefOfRPR.Sentence_RimpsycheRelationship_StayFriendsRecipient
                            : DefOfRPR.Sentence_RimpsycheRelationship_CalledOffRecipient;
                    }
                    //Either one called it off
                    if (closingPack != null) calledOffRel = pawn.relations.GetDirectRelation(relationDef, Partner);
                }
                //Progress
                if (calledOffRel == null
                    && totalCount >= MinConversationsToJudge
                    && 0.5f * (pawnScore + partnerScore) / totalCount >= ProgressMeanScore
                    && RPR_Utility.CanCreateRomanticRelation(pawn, Partner))
                {
                    var hangoutSuccessChance = RPR_InteractionUtility.GetHangoutSuccessChance(pawn, Partner);
                    progress = Rand.Chance(hangoutSuccessChance);
                    Log.Message($"hangoutSuccessChance:{hangoutSuccessChance}. progress:{progress}");
                    if (progress)
                    {
                        isBonding = InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, Partner);
                        progressFrom = relationDef;
                        if (!isBonding) //Psychic bond and Lovefriend log their own entry.
                        {
                            if (progressFrom == null) closingPack = DefOfRPR.Sentence_RimpsycheRelationship_BecameSweethearts;
                            else if (progressFrom == DefOfRPR.RPR_Sweetheart || progressFrom == DefOfRPR.RPR_Lovebuddy) closingPack = DefOfRPR.Sentence_RimpsycheRelationship_StartedDating;
                        }
                    }
                }
            }
            //Give memories and record (record before aftermath because of log order)
            RecordInteraction(initStage, reciStage, closingPack);
            Thought_Memory initThought = ThoughtMaker.MakeThought(thoughtDefToGive, initStage);
            Thought_Memory reciTthought = ThoughtMaker.MakeThought(thoughtDefToGive, reciStage);
            pawn.needs.mood.thoughts.memories.TryGainMemory(initThought, Partner);
            Partner.needs.mood.thoughts.memories.TryGainMemory(reciTthought, pawn);
            if (isRomantic)
            {
                //Date mood is its own thought.
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(DefOfRPR.RPR_HadDateMood, initStage), Partner);
                Partner.needs.mood.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(DefOfRPR.RPR_HadDateMood, reciStage), pawn);
                //ROR dates: 0.02. 0 (bad) ~ 0.02 (perfect).
                pawn.compPsyche().Sexuality.IncrementRelationshipWith(Partner, 0.005f * initStage);
                Partner.compPsyche().Sexuality.IncrementRelationshipWith(pawn, 0.005f * reciStage);
            }
            //Relation aftermath
            if (calledOffRel != null)
            {
                pawn.compPsyche().Relationship.DissolveCasualRelation(calledOffRel, true); //Both get "went nowhere". The notification comes from the DissolveCasualRelation postfix.
                return;
            }
            if (!progress) return;
            if (isBonding) RPR_Utility.BondAsLovers(pawn, Partner);
            else if (progressFrom == null) RPR_Utility.MakeSweetHearts(pawn, Partner);
            else if (progressFrom == DefOfRPR.RPR_Sweetheart || progressFrom == DefOfRPR.RPR_Lovebuddy) RPR_Utility.MakeDates(pawn, Partner);
            else if (progressFrom == DefOfRPR.RPR_Date) RPR_Utility.MakeLoveFriendsFromDate(pawn, Partner);
        }
        private const float CallOffStrikeChance = 0.25f;
        private const float AwkwardStrikeWeight = 1f;
        private const float UneventfulStrikeWeight = 0.4f;
        private const float PleasantStrikeWeight = 0.2f;
        private const int MinCallOffRun = 2;
        private const float MinCallOffStrikes = 0.8f; //Two uneventful dates.
        private static readonly List<Thought_Memory> tmpBadDates = new();
        public static float CallOffChance(Pawn caller, Pawn other, int thisStage)
        {
            int lastGoodAge = int.MaxValue;
            var memories = caller.needs.mood.thoughts.memories.Memories;
            for (int i = 0; i < memories.Count; i++)
            {
                var mem = memories[i];
                if (mem.def != DefOfRPR.RPR_HadDate || mem.otherPawn != other) continue;
                if (mem.CurStageIndex >= 3) { if (mem.age < lastGoodAge) lastGoodAge = mem.age; }
                else tmpBadDates.Add(mem);
            }
            int runCount = 1;
            float strikes = thisStage == 0 ? AwkwardStrikeWeight : thisStage == 1 ? UneventfulStrikeWeight : PleasantStrikeWeight; //This date. Its memory is given after the roll.
            foreach (var mem in tmpBadDates)
            {
                if (mem.age >= lastGoodAge) continue; //Before the last good date.
                int stage = mem.CurStageIndex;
                strikes += stage == 0 ? AwkwardStrikeWeight : stage == 1 ? UneventfulStrikeWeight : PleasantStrikeWeight;
                runCount++;
            }
            tmpBadDates.Clear();
            if (runCount < MinCallOffRun || strikes < MinCallOffStrikes) return 0f;
            var callerPsyche = caller.compPsyche(); //TODO: think about null or enabled check
            float crushStrength = 0f;
            if (RPR_FlirtUtility.GetCrushPawnIdNumber(caller, callerPsyche) == other.thingIDNumber)
            {
                float ticksLeft = callerPsyche.Relationship.crushEndTick - Find.TickManager.TicksGame;
                crushStrength = Mathf.InverseLerp(0f, (1f - DefOfRPR.RPR_Smitten.lerpOpinionToZeroAfterDurationPct) * DefOfRPR.RPR_Smitten.DurationTicks, ticksLeft); //1 until the last 30%, then down to 0
            }
            return CallOffStrikeChance * strikes * callerPsyche.Relationship.AfterDateBreakOffFactor(other) * (1f - crushStrength);
        }
        private const int MinConversationsToJudge = 3;
        protected static int StageFor(float Score, int conversationCount)
        {
            if (conversationCount <= 0) return 0;
            if (conversationCount < MinConversationsToJudge) return 1;
            float meanScore = Score / conversationCount;
            if (meanScore < 0f) return 0;
            if (meanScore < 2f) return 1;
            if (meanScore < 4f) return 2;
            if (meanScore < 8f) return 3;
            return 4;
        }
        public static int FriendlyStageFor(float score, int conversationCount)
        {
            if (conversationCount <= 0) return 0;
            if (conversationCount < MinConversationsToJudge) return 1;
            float meanScore = score / conversationCount;
            if (meanScore < 0f) return 0;
            if (meanScore < 4f) return 1;
            return 2;
        }
        public bool GoToHookup(out bool partnerSuggests)
        {
            partnerSuggests = false;
            var pawnPsyche = pawn.compPsyche();
            var relationAllowsGoToHookup = (pawnPsyche.TryGetRomanticRelationDef(Partner, out var relationDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relationDef));
            Log.Message($"GoToHookup called. isDate: {relationAllowsGoToHookup}");
            if (!relationAllowsGoToHookup) return false;
            if (!RPR_LovinUtility.WantsAndCanDoLovin(pawn, Partner)) return false;
            var partnerDriver = PartnerHangoutDriver;
            if (partnerDriver == null) return false;
            int totalCount = convoCount + partnerDriver.convoCount;
            if (totalCount < MinConversationsToJudge) return false; //The date didn't get far enough to talk about after
            float pawnMean = score / totalCount;
            float partnerMean = partnerDriver.score / totalCount;
            //TODO: Sexdrive maybe too influential? DesireFactor could easily go up to 1.5 consider alternative.
            float pawnFwd = pawnPsyche.Evaluate(RelationshipFormula.RPR_ForwardnessFactor) ; //0.85~1.15
            float partnerFwd = Partner.compPsyche().Evaluate(RelationshipFormula.RPR_ForwardnessFactor); //0.85~1.15
            float pawnSuggest = RPR_LovinUtility.NeedyForHookup(pawn) ? RPR_LovinUtility.DesireFactor(pawn) * DateHookupFactor(pawnMean * pawnFwd) : 0f;
            float partnerSuggest = RPR_LovinUtility.NeedyForHookup(Partner) ? RPR_LovinUtility.DesireFactor(Partner) * DateHookupFactor(partnerMean * partnerFwd) : 0f;
            bool committed = RelationshipDatabase.CommittedRelationsHash.Contains(relationDef); //Committed partners accept more readily
            float suggestChance;
            float acceptChance;
            if (pawnSuggest >= partnerSuggest)
            {
                suggestChance = Mathf.Clamp01(pawnSuggest);
                acceptChance = Mathf.Clamp01((committed ? RPR_LovinUtility.ReceptiveFactor(Partner) : RPR_LovinUtility.DesireFactor(Partner)) * DateHookupFactor(partnerMean));
            }
            else
            {
                partnerSuggests = true;
                suggestChance = Mathf.Clamp01(partnerSuggest);
                acceptChance = Mathf.Clamp01((committed ? RPR_LovinUtility.ReceptiveFactor(pawn) : RPR_LovinUtility.DesireFactor(pawn)) * DateHookupFactor(pawnMean));
            }
            Log.Message($"GoToHookup: pawnMean:{pawnMean} partnerMean:{partnerMean} pawnSuggest:{pawnSuggest} partnerSuggest:{partnerSuggest} acceptChance:{acceptChance}");
            return Rand.Chance(suggestChance * acceptChance);
        }

        private static float DateHookupFactor(float meanScore) //0 ~ 1. Becomes 1 at 8
        {
            float x = meanScore - ProgressMeanScore;
            if (x <= 0f) return 0f;
            return Mathf.Min(1f, 1.25f * x / (x + 1.25f));
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref convoCount, "convoCount");
        }
    }
}
