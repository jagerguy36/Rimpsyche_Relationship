using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_MakeoutLord : RPR_InteractionLord
    {
        protected virtual RPR_MakeoutDef MakeoutDef => null;
        public bool logInteraction = false;
        public TaleDef TaleDef => MakeoutDef?.taleDef;
        protected RPR_MakeoutLord() : base() { }
        protected RPR_MakeoutLord(Pawn initiator, Pawn recipient, JobDef ownedJob) : base(initiator, recipient, ownedJob)
        {
            durationTicks = GetRandomLovindurationTick();
            shouldCheckBond = InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(initiator, recipient);
        }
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
            Transition transition2 = new Transition(lordToil, lordToil_End);
            transition2.AddTrigger(new Trigger_TickCondition(InteractionFinished));
            //transition2.AddTrigger(new Trigger_Memo(ExternalJobDoneMemo));
            transition2.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                Log.Message("Makeout finished.");
                ApplyOutcome(lordToil);
                RecordInteraction();
            }));
            stateGraph.AddTransition(transition2);
            return stateGraph;
        }
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (!logInteraction) return;
            if (TaleDef != null)
            {
                TaleRecorder.RecordTale(TaleDef, Initiator, Recipient);
            }
            if (MakeoutDef != null)
            {
                Log.Message($"Logging makeout with override: {logNameOverride}");
                LogEntry_RPR_MakeoutLog entry = new LogEntry_RPR_MakeoutLog(MakeoutDef, Initiator, Recipient, logNameOverride, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        //TODO
        public static int GetRandomLovindurationTick()
        {
            return 2500;
        }
        public override void ApplyOutcome(LordToil toil)
        {
            Log.Message($"MakeoutLord Applying outcome.");
            if (shouldCheckBond) return; //Pawns who would have created bond should not become lovebuddies.
            if (Rand.Value < RPR_InteractionUtility.GetBecomeLoveBuddyAfterMakeoutChance(Initiator, Recipient))
                RPR_Utility.MakeLoveBuddies(Initiator, Recipient);
        }
        public override void Cleanup()
        {
            base.Cleanup();
            Log.Message("Makeout cleanup called");
            if (!shouldCheckBond) return;
            if (!RPR_Utility.PsychicBondExistsBetween(Initiator, Recipient)) return;
            RPR_Utility.BondAndBecomeLovers(Initiator, Recipient, false);
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref logInteraction, "logInteraction", true);
        }
    }
}
