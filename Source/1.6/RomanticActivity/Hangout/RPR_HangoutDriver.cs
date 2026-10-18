using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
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
                pawn.compPsyche()?.ReleaseBusy();
                if (condition != JobCondition.Succeeded && PartnerDriver != null)
                    PartnerDriver.partnerJobKilled = true;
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
                    if (!isRomantic || !GoToHookup())
                    {
                        partnerDriver?.EndJobWith(JobCondition.Succeeded);
                        return JobCondition.Succeeded;
                    }
                    if (!StartMakeoutJobs(pawn, Partner))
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
            if (compPsyche?.Enabled != true) return;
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
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (skipLog) return;
            //if (TaleDef != null)
            //{
            //    TaleRecorder.RecordTale(TaleDef, pawn, Partner);
            //}
            if (HangoutDef != null && !skipLog)
            {
                LogEntry_RPR_HangoutLog entry = new LogEntry_RPR_HangoutLog(HangoutDef, pawn, Partner, activityName, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        protected override void ApplyOutcome()
        {
            Log.Message($"RPR_HangoutDriver of {pawn.LabelShort} Entered ApplyOutcome");
            var partnerDriver = PartnerDriver;
            if (partnerDriver == null) return; //Interrupt job;
            RecordInteraction();
            Log.Message($"RPR_HangoutDriver of {pawn.LabelShort} Applying outcome. InitScore:{score} | ReciScore: {partnerDriver.score} | TotalConvoCount:{TotalConvoCount}");
            float pawnScore = score;
            float partnerScore = partnerDriver.score;
            int totalCount = TotalConvoCount;
            int initStage = StageFor(pawnScore, totalCount);
            Thought_Memory initThought = ThoughtMaker.MakeThought(DefOfRPR.RPR_HadHangout, initStage);
            pawn.needs.mood.thoughts.memories.TryGainMemory(initThought, Partner);

            int reciStage = StageFor(partnerScore, totalCount);
            Thought_Memory reciTthought = ThoughtMaker.MakeThought(DefOfRPR.RPR_HadHangout, reciStage);
            Partner.needs.mood.thoughts.memories.TryGainMemory(reciTthought, pawn);
            
            Log.Message($"isRomantic: {isRomantic}");
            if (totalCount <= 0) return;
            if (isRomantic != true) return; //Non-romantic hangouts cannot roll for RelationshipProgress. Non-romantic hangout cannot makeout after unless they are dates.
            float meanScore = 0.5f * (pawnScore + partnerScore) / totalCount;

            if (meanScore < 3f) return;
            var hangoutSuccessChance = RPR_InteractionUtility.GetHangoutSuccessChance(pawn, Partner);
            Log.Message($"hangoutSuccessChance:{hangoutSuccessChance}");
            if (Rand.Value < hangoutSuccessChance)
                RPR_InteractionUtility.ApplySuccessfulHangoutRelationshipOutcome(pawn, Partner);
        }
        private const int MinConversationsToJudge = 2;
        protected static int StageFor(float Score, int conversationCount)
        {
            if (conversationCount <= 0) return 0;
            float meanScore = Score / conversationCount;
            if (conversationCount < MinConversationsToJudge) return 1;
            if (meanScore < 0f) return 0;
            if (meanScore < 2f) return 1;
            if (meanScore < 4f) return 2;
            if (meanScore < 8f) return 3;
            return 4;
        }
        //TODO: Hookup after hangout chance
        private const float afterHookupChance = 0.7f;
        public bool GoToHookup()
        {
            var pawnPsyche = pawn.compPsyche();
            var relationAllowsGoToHookup = (pawnPsyche.TryGetRomanticRelationDef(Partner, out var relationDef) && RelationshipDatabase.AboveDateRelationsHash.Contains(relationDef));
            Log.Message($"GoToHookup called. isDate: {relationAllowsGoToHookup}");
            if (!relationAllowsGoToHookup) return false;
            if (!RPR_LovinUtility.WantsAndCanDoLovin(pawn, Partner)) return false;
            return Rand.Value < afterHookupChance;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref convoCount, "convoCount");
        }
    }
}
