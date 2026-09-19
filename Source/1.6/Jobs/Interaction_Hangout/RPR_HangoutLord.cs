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
        public bool isDate = false;
        public int TotalConvoCount => InitConvoCount + ReciConvoCount;
        protected virtual RPR_HangoutDef HangoutDef => null;
        public TaleDef TaleDef => HangoutDef?.taleDef;
        protected RPR_HangoutLord() : base() { }
        protected RPR_HangoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient) { }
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
            if (!isDate)
            {
                Transition transition2 = new Transition(lordToil, lordToil_End);
                transition2.AddTrigger(new Trigger_TickCondition(InteractionFinished));
                transition2.AddPreAction(new TransitionAction_Custom((Action)delegate
                {
                    Log.Message("Date finished.");
                    ApplyOutcome(lordToil);
                    RecordInteraction();
                    RollHangoutRelationshipProgress();
                }));
                stateGraph.AddTransition(transition2);
            }
            else
            {
                //Date Path
                LordToil lordToil2 = CreateMainLordToil();
                stateGraph.AddToil(lordToil2);
                Transition toSecondToil = new Transition(lordToil, lordToil2);
                toSecondToil.AddTrigger(new Trigger_TickCondition(() => InteractionFinished()));
                toSecondToil.AddPreAction(new TransitionAction_Custom((Action)delegate
                {
                    ApplyOutcome(lordToil);
                    if (!WantsToHookup(Initiator, Recipient))
                    {
                        RecordInteraction();
                        RollDateRelationshipProgress(false);
                        lord.GotoToil(lordToil_End);
                    }
                }));
                toSecondToil.AddPostAction(new TransitionAction_Custom((Action)delegate
                {
                    Log.Message("PostAction setting up hookup");
                    CleanState();
                    createdTick = Find.TickManager.TicksGame;
                    durationTicks = RPR_MakeoutLord.GetRandomLovindurationTick(Initiator, Recipient);
                    foreach (var jobDef in RelationshipDatabase.HookupJobDefs)
                    {
                        OwnJobDefs.Add(jobDef);
                    }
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
                secondToilSuccess.AddPreAction(new TransitionAction_Custom((Action)delegate
                {
                    Log.Message("Date with hookup finished.");
                    ApplyDateOutcome(Initiator, Recipient);
                    RecordDateInteraction();
                    RollDateRelationshipProgress(true);
                }));
                stateGraph.AddTransition(secondToilSuccess);
            }
            return stateGraph;
        }
        public bool StartMakeoutJobs(Pawn initiator, Pawn recipient)
        {
            return RPR_Hookup_MakeoutWorker.TryStartHookup(initiator, recipient, false);
        }
        //TODO: Get Needs factor
        public bool WantsToHookup(Pawn initiator, Pawn recipient)
        {
            bool wantsit = Rand.Value > 0.5f;
            Log.Message($"WantsToHookup: {wantsit}");
            return wantsit;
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
        }
        public void RollHangoutRelationshipProgress()
        {
            float meanScore = 0.5f * (InitScore + ReciScore) / TotalConvoCount;
            bool isSuccessful = (3f <= meanScore && isRomantic && Rand.Value < RPR_InteractionUtility.GetHangoutSuccessChance(Initiator, Recipient));
            if (isSuccessful) RPR_InteractionUtility.ApplySuccessfulHangoutRelationshipOutcome(Initiator, Recipient);
        }
        //public void RollDateRelationshipProgress(bool madeOut)
        //{
        //    float meanScore = 0.5f * (InitScore + ReciScore) / TotalConvoCount;
        //    bool isSuccessful = (3f <= meanScore && isRomantic && Rand.Value < RPR_InteractionUtility.GetHangoutSuccessChance(Initiator, Recipient));
        //    if (isSuccessful) RPR_InteractionUtility.ApplySuccessfulHangoutRelationshipOutcome(Initiator, Recipient);
        //}
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref InitConvoCount, "initConvoCount", 0);
            Scribe_Values.Look(ref ReciConvoCount, "reciConvoCount", 0);
            Scribe_Values.Look(ref isDate, "isDate", false);
        }
    }
}
