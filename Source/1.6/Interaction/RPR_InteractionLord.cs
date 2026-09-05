using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_InteractionLord : LordJob
    {
        protected const int GatherTimeoutTicks = 2500;
        protected int createdTick = -1;
        public Pawn Initiator;
        public Pawn Recipient;
        public int StartInteractionTick = -1;
        public string logNameOverride;
        public bool isRomantic = false;
        protected bool Started => StartInteractionTick >= 0;


        protected RPR_InteractionLord() { }

        protected RPR_InteractionLord(Pawn initiator, Pawn recipient)
        {
            createdTick = Find.TickManager.TicksGame;
            Initiator = initiator;
            Recipient = recipient;
        }

        protected virtual LordToil CreateMainLordToil() => new RPR_Interaction_LordToil();
        public abstract void EndInteraction();
        protected virtual bool ShouldBeCalledOff()
        {
            if (Initiator == null || Recipient == null) return true;
            if (Initiator.Dead || Recipient.Dead) return true;
            if (!Initiator.Spawned || !Recipient.Spawned) return true;
            if (Initiator.Map != Recipient.Map) return true;
            // Someone never made it to the rendezvous in time.
            int now = Find.TickManager.TicksGame;
            if (!Started && now - createdTick > GatherTimeoutTicks) return true;
            return false;
        }
        protected abstract bool DateFinished();
        protected virtual void ApplyOutcome(LordToil toil)
        {
            RecordHangout();
        }
        protected abstract void RecordHangout(List<RulePackDef> extraSentencePacks = null);

        //Reference LordJob_Joinable_Party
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
                Messages.Message("Date has been called off", MessageTypeDefOf.NeutralEvent);
            }));
            stateGraph.AddTransition(transition);
            Transition transition2 = new Transition(lordToil, lordToil_End);
            transition2.AddTrigger(new Trigger_TickCondition(DateFinished));
            transition2.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                //Messages.Message("Date finished.", MessageTypeDefOf.NeutralEvent);
                ApplyOutcome(lordToil);
            }));
            stateGraph.AddTransition(transition2);
            return stateGraph;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref createdTick, "createdTick", -1);
            Scribe_References.Look(ref Initiator, "initiator");
            Scribe_References.Look(ref Recipient, "recipient");
            Scribe_Values.Look(ref logNameOverride, "logNameOverride");
            Scribe_Values.Look(ref isRomantic, "isRomantic", false);
            Scribe_Values.Look(ref StartInteractionTick, "startInteractionTick", -1);
        }
    }
}
