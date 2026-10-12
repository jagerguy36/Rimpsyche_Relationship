using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutLord : RPR_InteractionLord
    {
        public int InitConvoCount = 0;
        public int ReciConvoCount = 0;
        public bool HangoutSuccessful = false;
        public int TotalConvoCount => InitConvoCount + ReciConvoCount;
        protected virtual RPR_HangoutDef HangoutDef => null;
        public TaleDef TaleDef => HangoutDef?.taleDef;
        protected RPR_HangoutLord() : base() { }
        protected RPR_HangoutLord(Pawn initiator, Pawn recipient, JobDef ownedJob) : base(initiator, recipient, ownedJob) { }
        public override StateGraph CreateGraph()
        {
            StateGraph stateGraph = new StateGraph();
            LordToil lordToil = CreateMainLordToil();
            stateGraph.AddToil(lordToil);
            LordToil_End lordToil_End = new LordToil_End();
            stateGraph.AddToil(lordToil_End);
            Transition transition = new Transition(lordToil, lordToil_End);
            transition.AddTrigger(new Trigger_TickCondition(ShouldBeCalledOff));
            transition.AddTrigger(new Trigger_PawnKilled());
            transition.AddTrigger(new Trigger_PawnLost());
            transition.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                Messages.Message("Interaction has been called off", MessageTypeDefOf.NeutralEvent);
            }));
            stateGraph.AddTransition(transition);
            //Afterwards
            LordToil lordToil2 = CreateMainLordToil();
            stateGraph.AddToil(lordToil2);
            Transition toSecondToil = new Transition(lordToil, lordToil2);
            toSecondToil.AddTrigger(new Trigger_TickCondition(() => InteractionFinished()));
            toSecondToil.AddPostAction(new TransitionAction_Custom((Action)delegate
            {
                Log.Message($"toSecondToil postAction called");
                RecordInteraction();
                ApplyOutcome(lordToil);
                if (!isRomantic || !GoToHookup(Initiator, Recipient))
                {
                    Log.Message($"GoToHookup false case entered");
                    lord.GotoToil(lordToil_End);
                    return;
                }
                Log.Message("PostAction setting up hookup");
                CleanState();
                createdTick = Find.TickManager.TicksGame;
                durationTicks = RPR_MakeoutLord.GetRandomLovindurationTick();
                if (!StartMakeoutJobs(Initiator, Recipient))
                {
                    lord.GotoToil(lordToil_End);
                }
            }));
            stateGraph.AddTransition(toSecondToil);

            Transition secondToilFail = new Transition(lordToil2, lordToil_End);
            secondToilFail.AddTrigger(new Trigger_TickCondition(ShouldBeCalledOff));
            secondToilFail.AddTrigger(new Trigger_PawnKilled());
            secondToilFail.AddTrigger(new Trigger_PawnLost());
            secondToilFail.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                Messages.Message("Interaction has been called off", MessageTypeDefOf.NeutralEvent);
            }));
            stateGraph.AddTransition(secondToilFail);

            Transition secondToilSuccess = new Transition(lordToil2, lordToil_End);
            secondToilSuccess.AddTrigger(new Trigger_TickCondition(InteractionFinished));
            //secondToilSuccess.AddTrigger(new Trigger_Memo(ExternalJobDoneMemo));
            secondToilSuccess.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                Log.Message("Date with hookup finished.");
            }));
            stateGraph.AddTransition(secondToilSuccess);
            return stateGraph;
        }
        public bool StartMakeoutJobs(Pawn initiator, Pawn recipient)
        {
            return RPR_Hookup_MakeoutWorker.TryStartHookup(initiator, recipient, true);
        }
        //TODO: Hookup after hangout chance
        private const float afterHookupChance = 0.7f;
        public bool GoToHookup(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var relationAllowsGoToHookup = (initPsyche.TryGetRomanticRelationDef(Recipient, out var relationDef) && RelationshipDatabase.AboveDateRelationsHash.Contains(relationDef));
            Log.Message($"GoToHookup called. isDate: {relationAllowsGoToHookup}");
            if (!relationAllowsGoToHookup) return false;
            if (!RPR_LovinUtility.WantsAndCanDoLovin(initiator, recipient)) return false;
            return Rand.Value < afterHookupChance;
        }
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (TaleDef != null)
            {
                TaleRecorder.RecordTale(TaleDef, Initiator, Recipient);
            }
            if (HangoutDef != null)
            {
                Log.Message($"Logging hangout with override: {logNameOverride}");
                LogEntry_RPR_HangoutLog entry = new LogEntry_RPR_HangoutLog(HangoutDef, Initiator, Recipient, logNameOverride, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        private const int MinConversationsToJudge = 2;
        public static int StageFor(float Score, int conversationCount)
        {
            float meanScore = Score / conversationCount;
            if (conversationCount < MinConversationsToJudge) return 1;
            if (meanScore < 0f) return 0;
            if (meanScore < 2f) return 1;
            if (meanScore < 4f) return 2;
            if (meanScore < 8f) return 3;
            return 4;
        }
        public override void ApplyOutcome(LordToil toil)
        {
            Log.Message($"HangoutLord Applying outcome. InitScore:{InitScore} | ReciScore: {ReciScore} | TotalConvoCount:{TotalConvoCount}");
            int initStage = StageFor(InitScore, TotalConvoCount);
            Thought_Memory initThought = ThoughtMaker.MakeThought(DefOfRPR.RPR_HadHangout, initStage);
            Initiator.needs.mood.thoughts.memories.TryGainMemory(initThought, Recipient);
            int reciStage = StageFor(ReciScore, TotalConvoCount);
            Thought_Memory reciTthought = ThoughtMaker.MakeThought(DefOfRPR.RPR_HadHangout, reciStage);
            Recipient.needs.mood.thoughts.memories.TryGainMemory(reciTthought, Initiator);
            Log.Message($"isRomantic: {isRomantic}");
            if (!isRomantic) return; //Non-romantic hangouts cannot roll for RelationshipProgress. Non-romantic hangout cannot makeout after unless they are dates.
            float meanScore = 0.5f * (InitScore + ReciScore) / TotalConvoCount;
            if (meanScore < 3f) return;
            var hangoutSuccessChance = RPR_InteractionUtility.GetHangoutSuccessChance(Initiator, Recipient);
            Log.Message($"hangoutSuccessChance:{hangoutSuccessChance}");
            if (Rand.Value < hangoutSuccessChance)
                RPR_InteractionUtility.ApplySuccessfulHangoutRelationshipOutcome(Initiator, Recipient);
        }
        public override void Cleanup()
        {
            base.Cleanup();
            Log.Message("Cleaning up Hangout: Interaction Notified");
            RPR_InteractionUtility.NotifyHangout(Initiator, Recipient);
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref InitConvoCount, "initConvoCount", 0);
            Scribe_Values.Look(ref ReciConvoCount, "reciConvoCount", 0);
            Scribe_Values.Look(ref HangoutSuccessful, "HangoutSuccessful", false);
        }
    }
}
