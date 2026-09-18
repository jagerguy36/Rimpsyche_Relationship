using RimWorld;
using System;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_InteractionLord : LordJob
    {
        protected const int GatherTimeoutTicks = 2500;
        public readonly HashSet<JobDef> OwnJobDefs = [];

        protected int createdTick = -1;
        public Pawn Initiator;
        public Pawn Recipient;
        public float InitScore = 0f;
        public float ReciScore = 0f;
        protected int durationTicks = 2500;
        protected bool initArrived;
        protected bool reciArrived;
        protected bool initReady;
        protected bool reciReady;
        public int StartInteractionTick = -1;
        public string logNameOverride;
        public bool isRomantic = false;
        public bool drawNude = false;
        protected bool ending;
        protected bool Started => StartInteractionTick >= 0;
        protected void CleanState()
        {
            createdTick = -1;
            InitScore = 0f;
            ReciScore = 0f;
            durationTicks = 2500;
            initArrived = false;
            reciArrived = false;
            initReady = false;
            reciReady = false;
            StartInteractionTick = -1;
            logNameOverride = null;
            isRomantic = false;
            ending = false;
        }

        protected RPR_InteractionLord()
        {
            AddJobs();
        }
        protected RPR_InteractionLord(Pawn initiator, Pawn recipient)
        {
            createdTick = Find.TickManager.TicksGame;
            Initiator = initiator;
            Recipient = recipient;
            AddJobs();
        }
        public Pawn Other(Pawn p) => (p == Initiator) ? Recipient : Initiator;
        protected virtual LordToil CreateMainLordToil() => new RPR_Interaction_LordToil();
        public void Notify_Arrived(Pawn p)
        {
            if (p == Initiator) initArrived = true;
            else if (p == Recipient) reciArrived = true;
        }
        public void Notify_Ready(Pawn p)
        {
            Log.Message($"Notify_Ready registered for {p.LabelShort}");
            if (p == Initiator) initReady = true;
            else if (p == Recipient) reciReady = true;
        }
        public bool CheckBothNearSpot()
        {
            if (!initArrived || !reciArrived) return false;
            return true;
        }
        /// Called every tick by both gather toils. First call that sees both present starts the clock.
        public bool CheckForStart()
        {
            if (StartInteractionTick >= 0) return true;
            if (!initReady || !reciReady) return false;
            StartInteractionTick = Find.TickManager.TicksGame;
            return true;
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
                Messages.Message("Interaction has been called off", MessageTypeDefOf.NeutralEvent);
            }));
            stateGraph.AddTransition(transition);
            Transition transition2 = new Transition(lordToil, lordToil_End);
            transition2.AddTrigger(new Trigger_TickCondition(InteractionFinished));
            transition2.AddPreAction(new TransitionAction_Custom((Action)delegate
            {
                Log.Message("Date finished.");
                ApplyOutcome(lordToil);
            }));
            stateGraph.AddTransition(transition2);
            return stateGraph;
        }
        public virtual void EndInteraction()
        {
            if (ending) return;
            ending = true;
            EndJobIfOwnInteraction(Initiator);
            EndJobIfOwnInteraction(Recipient);
        }
        protected void EndJobIfOwnInteraction(Pawn p)
        {
            if (p?.jobs?.curJob == null) return;
            if (!IsOwnJob(p.jobs.curJob.def)) return;
            p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }
        protected bool IsOwnJob(JobDef def) => OwnJobDefs.Contains(def);
        protected bool IsInteracting(Pawn p) => p.jobs?.curJob != null && IsOwnJob(p.jobs.curJob.def);

        protected virtual bool ShouldBeCalledOff()
        {
            if (Initiator == null || Recipient == null) { Log.Message("1"); return true; }
            if (Initiator.Dead || Recipient.Dead) { Log.Message("2"); return true; }
            if (!Initiator.Spawned || !Recipient.Spawned) { Log.Message("3"); return true; }
            if (Initiator.Map != Recipient.Map) { Log.Message("4"); return true; }
            // Someone never made it to the rendezvous in time.
            int now = Find.TickManager.TicksGame;
            if (!Started && now - createdTick > GatherTimeoutTicks) { Log.Message("5"); return true; }
            // Poll for job loss instead of hooking finish actions — no re-entrancy.
            if (!IsInteracting(Initiator) || !IsInteracting(Recipient)) { Log.Message("6"); return true; }
            return false;
        }
        protected virtual bool InteractionFinished()
        {
            if (ending) return true;
            int now = Find.TickManager.TicksGame;
            // Date ran its course. Both pawns end on the same tick.
            if (Started && now - StartInteractionTick >= durationTicks) return true;
            return false;
        }
        public virtual void ApplyOutcome(LordToil toil, bool record = true)
        {
            if (record) RecordInteraction();
        }
        protected abstract void RecordInteraction(List<RulePackDef> extraSentencePacks = null);
        protected abstract void AddJobs();

        protected static void TryAddCheaterThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs.mood != null)
            {
                //TODO: Make a new cheated on thought or adjust it before gaining
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
        }
        protected static void TryAddDisappointedThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs.mood != null)
            {
                //TODO: Make a new cheated on thought or adjust it before gaining
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
        }
        public override void ExposeData()
        {
            Scribe_Values.Look(ref createdTick, "createdTick", -1);
            Scribe_References.Look(ref Initiator, "initiator");
            Scribe_References.Look(ref Recipient, "recipient");
            Scribe_Values.Look(ref InitScore, "initScore", 0f);
            Scribe_Values.Look(ref ReciScore, "reciScore", 0f);
            Scribe_Values.Look(ref durationTicks, "durationTicks", 2500);
            Scribe_Values.Look(ref initArrived, "initArrived", false);
            Scribe_Values.Look(ref reciArrived, "reciArrived", false);
            Scribe_Values.Look(ref initReady, "initReady", false);
            Scribe_Values.Look(ref reciReady, "reciReady", false);
            Scribe_Values.Look(ref StartInteractionTick, "startInteractionTick", -1);
            Scribe_Values.Look(ref logNameOverride, "logNameOverride");
            Scribe_Values.Look(ref isRomantic, "isRomantic", false);
            Scribe_Values.Look(ref drawNude, "drawNude", false);
            Scribe_Values.Look(ref ending, "ending", false);
        }
    }
}
