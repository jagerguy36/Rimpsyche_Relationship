using RimWorld;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public enum HangoutKind { Friendly, Sweet, Date } //Friendly: friends | Sweet: romantic pair not dating yet | Date: dating or committed pair.

    //Assume Psyche.Enabled check is already done.
    public abstract class RPR_HangoutDriver : RPR_BaseRelationJobDriver
    {
        public int convoCount;
        public HangoutKind hangoutKind;
        protected virtual RPR_HangoutDef HangoutDef => null;
        public TaleDef TaleDef => HangoutDef?.taleDef;
        public RPR_HangoutDriver PartnerHangoutDriver => Partner?.jobs?.curDriver is RPR_HangoutDriver driver && driver.Partner == pawn ? driver : null;
        public int TotalConvoCount => convoCount + PartnerHangoutDriver.convoCount;
        protected const int BaseFriendlyChatIntervalTicks = 1000;
        protected const int BaseRomanticChatIntervalTicks = 600;
        protected float chatIntervalTicks = 1000f;
        protected override IEnumerable<Toil> MakeNewToils()
        {
            pawn.compPsyche()?.TryClaimBusy();
            this.AddFinishAction((condition) => {
                var pawnPsyche = pawn.compPsyche();
                pawnPsyche?.ReleaseBusy();
                if (condition != JobCondition.Succeeded && PartnerDriver != null)
                    PartnerDriver.partnerJobKilled = true;
                if (ActivityStarted)
                {
                    //Record the date/hangout for this pawn. each driver records its own side
                    var relationship = pawnPsyche?.Relationship;
                    if (hangoutKind == HangoutKind.Date) relationship?.Notify_DateWith(Partner);
                    else relationship?.Notify_Hangout();
                    HangoutTimeSpent(pawn, Partner, Mathf.Clamp01((Find.TickManager.TicksGame - activityStartTick) / (float)durationTicks), hangoutKind);
                    //Cut short: only the pawn whose job ended first logs it
                    if (condition != JobCondition.Succeeded && !outcomeHandled && !partnerJobKilled && !skipLog && HangoutDef != null)
                    {
                        List<RulePackDef> sentencePacks = new List<RulePackDef> { DefOfRPR.Sentence_RimpsycheRelationship_CutShort };
                        Find.PlayLog.Add(new LogEntry_RPR_HangoutLog(HangoutDef, pawn, Partner, activityName, hangoutKind, 0, 0, sentencePacks));
                    }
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
                    if (hangoutKind == HangoutKind.Friendly || !GoToHookup(out bool partnerSuggests))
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
        public static void HangoutTimeSpent(Pawn pawn, Pawn partner, float share, HangoutKind hangoutKind) { }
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
            float baseIntervalTicks = BaseFriendlyChatIntervalTicks;
            if (hangoutKind != HangoutKind.Friendly) baseIntervalTicks = BaseRomanticChatIntervalTicks;
            chatIntervalTicks = baseIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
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
                if (hangoutKind == HangoutKind.Date)
                {
                    if (pawn.compPsyche().TryGetRomanticRelationDef(Partner, out var relationDef) && RelationshipDatabase.CommittedRelationsHash.Contains(relationDef))
                        reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_CoupleReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_CoupleReaction;
                    else
                        reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_DateReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_DateReaction;
                }
                else if (hangoutKind == HangoutKind.Sweet) reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_SweetReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_SweetReaction;
                else reactionPack = initStage == reciStage ? DefOfRPR.Sentence_RimpsycheRelationship_FriendlyReactionTogether : DefOfRPR.Sentence_RimpsycheRelationship_FriendlyReaction;
                List<RulePackDef> sentencePacks = new List<RulePackDef> { reactionPack };
                if (closingPack != null) sentencePacks.Add(closingPack);
                LogEntry_RPR_HangoutLog entry = new LogEntry_RPR_HangoutLog(HangoutDef, pawn, Partner, activityName, hangoutKind, initStage, reciStage, sentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        private const float MakeOfficialProgressMeanScore = 3f;
        private const float StartDateProgressMeanScore = 2f;
        protected override void ApplyOutcome()
        {
            var partnerDriver = PartnerDriver;
            if (partnerDriver == null) return; //Interrupt job;
            //Log.Message($"RPR_HangoutDriver of {pawn.LabelShort} Applying outcome. InitScore:{score} | ReciScore: {partnerDriver.score} | TotalConvoCount:{TotalConvoCount}");
            float pawnScore = score;
            float partnerScore = partnerDriver.score;
            int totalCount = TotalConvoCount;
            int initStage = StageFor(pawnScore, totalCount);
            int reciStage = StageFor(partnerScore, totalCount);
            if (hangoutKind == HangoutKind.Friendly)
            {
                initStage = Mathf.Min(initStage, 2);
                reciStage = Mathf.Min(reciStage, 2);
            }
            RulePackDef closingPack = null;
            DirectPawnRelation calledOffRel = null;
            bool progress = false;
            bool isBonding = false;
            PawnRelationDef progressFrom = null;
            if (hangoutKind != HangoutKind.Friendly) //Friendly hangouts can't call off or progress the relationship.
            {
                pawn.compPsyche().TryGetRomanticRelationDef(Partner, out var relationDef);
                //Call off progression.
                if ((initStage <= 2 || reciStage <= 2) && (relationDef == DefOfRPR.RPR_Sweetheart || relationDef == DefOfRPR.RPR_Date))
                {
                    //"better off as friends"
                    if (initStage <= 2 && Rand.Chance(CallOffChance(pawn, Partner, initStage)))
                    {
                        //Sweethearts never tried dating: their own line, no "better off as friends".
                        if (relationDef == DefOfRPR.RPR_Sweetheart) closingPack = DefOfRPR.Sentence_RimpsycheRelationship_SweetheartEndedInitiator;
                        else closingPack = pawn.relations.OpinionOf(Partner) - relationDef.opinionOffset > Pawn_RelationsTracker.FriendOpinionThreshold
                            ? DefOfRPR.Sentence_RimpsycheRelationship_StayFriendsInitiator
                            : DefOfRPR.Sentence_RimpsycheRelationship_CalledOffInitiator;
                    }
                    else if (reciStage <= 2 && Rand.Chance(CallOffChance(Partner, pawn, reciStage)))
                    {
                        if (relationDef == DefOfRPR.RPR_Sweetheart) closingPack = DefOfRPR.Sentence_RimpsycheRelationship_SweetheartEndedRecipient;
                        else closingPack = Partner.relations.OpinionOf(pawn) - relationDef.opinionOffset > Pawn_RelationsTracker.FriendOpinionThreshold
                            ? DefOfRPR.Sentence_RimpsycheRelationship_StayFriendsRecipient
                            : DefOfRPR.Sentence_RimpsycheRelationship_CalledOffRecipient;
                    }
                    //Either one called it off
                    if (closingPack != null) calledOffRel = pawn.relations.GetDirectRelation(relationDef, Partner);
                }
                //Progress
                if (calledOffRel == null
                    && totalCount >= MinConversationsToJudge
                    && 0.5f * (pawnScore + partnerScore) / totalCount >= (relationDef == DefOfRPR.RPR_Sweetheart || relationDef == DefOfRPR.RPR_Lovebuddy ? StartDateProgressMeanScore : MakeOfficialProgressMeanScore)
                    && (relationDef != null || RPR_Utility.CanCreateRomanticRelation(pawn, Partner)))
                {
                    var hangoutSuccessChance = RPR_InteractionUtility.GetHangoutSuccessChance(pawn, Partner);
                    progress = Rand.Chance(hangoutSuccessChance);
                    if (progress)
                    {
                        isBonding = InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, Partner);
                        progressFrom = relationDef;
                        if (!isBonding) //Psychic bond and Lovefriend log their own entry.
                        {
                            if (progressFrom == null) closingPack = DefOfRPR.Sentence_RimpsycheRelationship_BecameSweethearts;
                            else if (progressFrom == DefOfRPR.RPR_Sweetheart || progressFrom == DefOfRPR.RPR_Lovebuddy) closingPack = DefOfRPR.Sentence_RimpsycheRelationship_StartedDating; //Lovebuddies should not be able to reach here, but if they do promote them to dates.
                        }
                    }
                }
            }
            //Give memories and record (record before aftermath because of log order)
            RecordInteraction(initStage, reciStage, closingPack);
            ThoughtDef opinionDef = hangoutKind == HangoutKind.Date ? DefOfRPR.RPR_HadDate : DefOfRPR.RPR_HadHangout;
            ThoughtDef moodDef = hangoutKind == HangoutKind.Date ? DefOfRPR.RPR_HadDateMood : DefOfRPR.RPR_HadHangoutMood;
            pawn.needs.mood?.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(opinionDef, initStage), Partner);
            Partner.needs.mood?.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(opinionDef, reciStage), pawn);
            pawn.needs.mood?.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(moodDef, initStage), Partner);
            Partner.needs.mood?.thoughts.memories.TryGainMemory(ThoughtMaker.MakeThought(moodDef, reciStage), pawn);
            if (hangoutKind != HangoutKind.Friendly)
            {
                //ROR dates: 0.02. 0 (bad) ~ 0.02 (perfect).
                float increment = 0.0025f;
                if (hangoutKind == HangoutKind.Date) increment = 0.005f;
                pawn.compPsyche().Sexuality.IncrementRelationshipWith(Partner, increment * initStage);
                Partner.compPsyche().Sexuality.IncrementRelationshipWith(pawn, increment * reciStage);
            }
            //Relation aftermath
            if (calledOffRel != null)
            {
                pawn.compPsyche().Relationship.DissolveCasualRelation(calledOffRel, true); //Both get "went nowhere". The notification comes from the DissolveCasualRelation postfix.
                return;
            }
            if (initStage >= 3) FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
            if (reciStage >= 3) FleckMaker.ThrowMetaIcon(Partner.Position, Partner.Map, FleckDefOf.Heart);
            if (!progress) return;
            if (isBonding) RPR_Utility.BondAsLovers(pawn, Partner);
            else if (progressFrom == null) RPR_Utility.MakeSweetHearts(pawn, Partner);
            else if (progressFrom == DefOfRPR.RPR_Sweetheart || progressFrom == DefOfRPR.RPR_Lovebuddy) RPR_Utility.MakeDates(pawn, Partner); //Lovebuddies should not be able to reach here. But if they do somehow reached here, promote them.
            else if (progressFrom == DefOfRPR.RPR_Date) RPR_Utility.MakeLoveFriendsFromDate(pawn, Partner);
        }
        private const float CallOffStrikeChance = 0.25f;
        private const float AwkwardStrikeWeight = 1f;
        private const float UneventfulStrikeWeight = 0.4f;
        private const float PleasantStrikeWeight = 0.2f;
        private const int MinCallOffRun = 2;
        private const float MinCallOffStrikes = 0.8f; //Two uneventful dates.
        private const int MinSweetheartAwkwardRun = 2;
        private static readonly List<Thought_Memory> tmpBadDates = new();
        public static float CallOffChance(Pawn caller, Pawn other, int thisStage)
        {
            var memories = caller.needs.mood?.thoughts.memories.Memories;
            if (memories == null) return 0f;
            float strikes;
            var sweetheartRel = caller.relations.GetDirectRelation(DefOfRPR.RPR_Sweetheart, other);
            if (sweetheartRel != null) //Sweetheart branch
            {
                if (thisStage != 0) return 0f;
                int lastGoodAge = Find.TickManager.TicksGame - sweetheartRel.startTicks; //Only hangouts since they became Sweethearts.
                for (int i = 0; i < memories.Count; i++)
                {
                    var mem = memories[i];
                    if (mem.def != DefOfRPR.RPR_HadHangout || mem.otherPawn != other) continue;
                    if (mem.CurStageIndex >= 2) { if (mem.age < lastGoodAge) lastGoodAge = mem.age; }
                    else if (mem.CurStageIndex == 0) tmpBadDates.Add(mem);
                }
                int runCount = 1; //This hangout. Its memory is given after the roll.
                foreach (var mem in tmpBadDates)
                {
                    if (mem.age >= lastGoodAge) continue; //Before the last great hangout, or before they became Sweethearts.
                    runCount++;
                }
                tmpBadDates.Clear();
                if (runCount < MinSweetheartAwkwardRun) return 0f;
                strikes = runCount * AwkwardStrikeWeight;
            }
            else
            {
                int lastGoodAge = int.MaxValue;
                for (int i = 0; i < memories.Count; i++)
                {
                    var mem = memories[i];
                    if (mem.def != DefOfRPR.RPR_HadDate || mem.otherPawn != other) continue;
                    if (mem.CurStageIndex >= 3) { if (mem.age < lastGoodAge) lastGoodAge = mem.age; }
                    else tmpBadDates.Add(mem);
                }
                int runCount = 1;
                strikes = thisStage == 0 ? AwkwardStrikeWeight : thisStage == 1 ? UneventfulStrikeWeight : PleasantStrikeWeight; //This date. Its memory is given after the roll.
                foreach (var mem in tmpBadDates)
                {
                    if (mem.age >= lastGoodAge) continue; //Before the last good date.
                    int stage = mem.CurStageIndex;
                    strikes += stage == 0 ? AwkwardStrikeWeight : stage == 1 ? UneventfulStrikeWeight : PleasantStrikeWeight;
                    runCount++;
                }
                tmpBadDates.Clear();
                if (runCount < MinCallOffRun || strikes < MinCallOffStrikes) return 0f;
            }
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
        public bool GoToHookup(out bool partnerSuggests)
        {
            partnerSuggests = false;
            var pawnPsyche = pawn.compPsyche();
            var relationAllowsGoToHookup = (pawnPsyche.TryGetRomanticRelationDef(Partner, out var relationDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relationDef));
            if (!relationAllowsGoToHookup) return false;
            if (!RPR_LovinUtility.WantsAndCanDoLovin(pawn, Partner)) return false;
            var partnerDriver = PartnerHangoutDriver;
            if (partnerDriver == null) return false;
            int totalCount = convoCount + partnerDriver.convoCount;
            if (totalCount < MinConversationsToJudge) return false; //The date didn't get far enough to talk about after
            float pawnMean = score / totalCount;
            float partnerMean = partnerDriver.score / totalCount;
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
            //Log.Message($"GoToHookup: pawnMean:{pawnMean} partnerMean:{partnerMean} pawnSuggest:{pawnSuggest} partnerSuggest:{partnerSuggest} acceptChance:{acceptChance}");
            return Rand.Chance(suggestChance * acceptChance);
        }

        private static float DateHookupFactor(float meanScore) //0 ~ 1. Becomes 1 at 5
        {
            float x = meanScore - MakeOfficialProgressMeanScore;
            if (x <= 0f) return 0f;
            return Mathf.Min(1f, 2f * x / (x + 2f));
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref convoCount, "convoCount");
            Scribe_Values.Look(ref hangoutKind, "hangoutKind", HangoutKind.Friendly);
            Scribe_Values.Look(ref chatIntervalTicks, "chatIntervalTicks", 1000f);
        }
    }
}
