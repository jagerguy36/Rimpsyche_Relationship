using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutLord : RPR_InteractionLord
    {
        public int InitConvoCount = 0;
        public int ReciConvoCount = 0;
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

            if (canMakeoutAfter)
            {
                //Second Toil Path
                LordToil lordToil2 = CreateMainLordToil();
                stateGraph.AddToil(lordToil2);
                Transition transition3 = new Transition(lordToil, lordToil2);
                transition3.AddTrigger(new Trigger_TickCondition(() => InteractionFinished() && ShouldMakeout()));
                transition3.AddPreAction(new TransitionAction_Custom((Action)delegate
                {
                    //Messages.Message("Date finished.", MessageTypeDefOf.NeutralEvent);
                    ApplyOutcome(lordToil);
                }));
                transition3.AddPostAction(new TransitionAction_Custom((Action)delegate
                {
                    StartMakeoutJobs();
                }));
                stateGraph.AddTransition(transition3);

                Transition transition4 = new Transition(lordToil2, lordToil_End);
                transition4.AddTrigger(new Trigger_TickCondition(ShouldBeCalledOff));
                transition4.AddTrigger(new Trigger_PawnKilled());
                transition4.AddTrigger(new Trigger_PawnLost());
                transition4.AddPreAction(new TransitionAction_Custom((Action)delegate
                {
                    Messages.Message("Interaction has been called off", MessageTypeDefOf.NeutralEvent);
                }));
                stateGraph.AddTransition(transition4);

                Transition transition5 = new Transition(lordToil2, lordToil_End);
                transition5.AddTrigger(new Trigger_TickCondition(InteractionFinished));
                transition5.AddPreAction(new TransitionAction_Custom((Action)delegate
                {
                    //Messages.Message("Date finished.", MessageTypeDefOf.NeutralEvent);
                    ApplyOutcome2(lordToil);
                }));
                stateGraph.AddTransition(transition5);
            }

            Transition transition2 = new Transition(lordToil, lordToil_End);
            transition2.AddTrigger(new Trigger_TickCondition(InteractionFinished));
            transition2.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                //Messages.Message("Date finished.", MessageTypeDefOf.NeutralEvent);
                ApplyOutcome(lordToil);
            }));
            stateGraph.AddTransition(transition2);
            return stateGraph;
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
        protected override void ApplyOutcome(LordToil toil)
        {
            base.ApplyOutcome(toil);
            Log.Message($"HangoutLord Applying outcome. InitScore:{InitScore} | ReciScore: {ReciScore} | TotalConvoCount:{TotalConvoCount}");
            int initStage = StageFor(InitScore, TotalConvoCount);
            Thought_Memory initThought = ThoughtMaker.MakeThought(DefOfRPR.RPR_HadHangout, initStage);
            Initiator.needs.mood.thoughts.memories.TryGainMemory(initThought, Recipient);
            int reciStage = StageFor(ReciScore, TotalConvoCount);
            Thought_Memory reciTthought = ThoughtMaker.MakeThought(DefOfRPR.RPR_HadHangout, reciStage);
            Recipient.needs.mood.thoughts.memories.TryGainMemory(reciTthought, Initiator);
            float meanScore = 0.5f * (InitScore + ReciScore) / TotalConvoCount;

            if (3f <= meanScore && isRomantic && Rand.Value < RelationUtility.GetHangoutSuccessChance(Initiator, Recipient))
            {
                //Add sweetheart or date relationship
                Log.Message("Become Sweethearts or Dates");
                Initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, Recipient);
                var relationToAdd = DefOfRPR.RPR_Sweetheart;
                bool isEntryPoint = true;
                var initPsyche = Initiator.compPsyche();
                if (initPsyche.Sexuality.TryGetRomanticRelationDef(Recipient, out var relationDef) && relationDef == DefOfRPR.RPR_Lovebuddy)
                {
                    relationToAdd = DefOfRPR.RPR_Date;
                    isEntryPoint = false;
                    Initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, Recipient);
                    Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                }
                else
                {
                    Messages.Message("Became Sweethearts", MessageTypeDefOf.NeutralEvent);
                }
                if (isEntryPoint)
                {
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
                }
                Initiator.relations.AddDirectRelation(relationToAdd, Recipient);
            }
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref InitConvoCount, "initConvoCount", 0);
            Scribe_Values.Look(ref ReciConvoCount, "reciConvoCount", 0);
        }
    }
}
