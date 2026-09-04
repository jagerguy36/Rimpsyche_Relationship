using RimWorld;
using System;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutLord : LordJob
    {
        public Pawn Initiator;

        public Pawn Recipient;

        public string logNameOverride;

        public int StartInteractionTick;

        protected virtual RPR_HangoutDef HangoutDef => null;

        public TaleDef TaleDef => HangoutDef?.taleDef;


        protected RPR_HangoutLord() {}

        protected RPR_HangoutLord(Pawn initiator, Pawn recipient)
        {
            Initiator = initiator;
            Recipient = recipient;
        }

        protected abstract LordToil CreateMainLordToil();
        public abstract void EndDate();
        protected virtual bool ShouldBeCalledOff()
        {
            if (Initiator == null || Recipient == null) return true;
            if (Initiator.Dead || Recipient.Dead) return true;
            if (!Initiator.Spawned || !Recipient.Spawned) return true;
            if (Initiator.Map != Recipient.Map) return true;
            return false;
        }
        protected abstract bool DateFinished();
        protected virtual void ApplyOutcome(LordToil toil)
        {
            RecordHangout();
        }
        protected virtual void RecordHangout()
        {
            if (TaleDef != null)
            {
                TaleRecorder.RecordTale(TaleDef, Initiator, Recipient);
            }
            if (HangoutDef != null)
            {
                Log.Message($"Logging hangout with override: {logNameOverride}");
                LogEntry_RPR_HangoutLog entry = new LogEntry_RPR_HangoutLog(HangoutDef, Initiator, Recipient, logNameOverride);
                Find.PlayLog.Add(entry);
            }
        }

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
            Scribe_References.Look(ref Initiator, "initiator");
            Scribe_References.Look(ref Recipient, "recipient");
            Scribe_Values.Look(ref StartInteractionTick, "startInteractionTick", 0);
        }
    }
}
