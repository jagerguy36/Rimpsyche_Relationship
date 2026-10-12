using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_InteractionLord : LordJob
    {
        protected const int GatherTimeoutTicks = 7500;

        protected int createdTick = -1;
        public Pawn Initiator;
        public Pawn Recipient;
        public JobDef OwnedJob;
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
        public bool shouldCheckBond = false;
        public bool drawNude = false;
        protected bool ending = false;
        public bool shouldCheckDuration = true;
        public bool ignoreRecipientJob = false;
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
            ending = false;
            //variables that should not be cleaned with appending hookup
            //isRomantic
            //shouldCheckBond
            //shouldCheckDuration
        }

        protected RPR_InteractionLord() { }
        protected RPR_InteractionLord(Pawn initiator, Pawn recipient, JobDef ownedJob)
        {
            createdTick = Find.TickManager.TicksGame;
            Initiator = initiator;
            Recipient = recipient;
            OwnedJob = ownedJob;
        }
        public Pawn Other(Pawn p) => (p == Initiator) ? Recipient : Initiator;
        protected virtual LordToil CreateMainLordToil() => new RPR_Interaction_LordToil();

        //public const string ExternalJobDoneMemo = "RPR_ExternalJobDone";
        //public void Notify_ExternalJobFinished()
        //{
        //    if (ending) return;
        //    lord?.ReceiveMemo(ExternalJobDoneMemo);
        //}
        public void Notify_Arrived(Pawn p)
        {
            if (p == Initiator) initArrived = true;
            else if (p == Recipient) reciArrived = true;
        }
        public void Notify_Ready(Pawn p)
        {
            if (p == Initiator) initReady = true;
            else if (p == Recipient) reciReady = true;
        }
        public bool CheckBothNearSpot()
        {
            if (!initArrived || !reciArrived) return false;
            return true;
        }
        // Called every tick by both gather toils. First call that sees both present starts the clock.
        public bool CheckForStart()
        {
            if (StartInteractionTick >= 0) return true;
            if (!initReady || !reciReady) return false;
            StartInteractionTick = Find.TickManager.TicksGame;
            return true;
        }
        //CreateGraph Needs to be defined
        public virtual void EndInteraction()
        {
            if (ending) return;
            ending = true;
            EndJobIfOwnInteraction(Initiator);
            EndJobIfOwnInteraction(Recipient);
        }
        protected void EndJobIfOwnInteraction(Pawn p)
        {
            if (!IsOwnJob(p.jobs?.curJob?.def)) return;
            p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }
        protected bool IsOwnJob(JobDef def) => OwnedJob == def;
        protected bool IsInteracting(Pawn p) => IsOwnJob(p.jobs?.curJob?.def);

        protected virtual bool ShouldBeCalledOff()
        {
            if (Initiator == null || Recipient == null) return true;
            if (Initiator.Dead || Recipient.Dead) return true;
            if (!Initiator.Spawned || !Recipient.Spawned) return true;
            if (Initiator.Drafted || Recipient.Drafted) return true;
            if (Initiator.Map != Recipient.Map) return true;
            // Someone never made it to the rendezvous in time.
            int now = Find.TickManager.TicksGame;
            if (!Started && now - createdTick > GatherTimeoutTicks) { Log.Message("5"); return true; }
            // Poll for job loss instead of hooking finish actions — no re-entrancy.
            if (!IsInitiatorInteracting() || !IsRecipientInteracting()) { Log.Message("6"); return true; }
            return false;
        }
        public virtual bool IsInitiatorInteracting()
        {
            return IsInteracting(Initiator);
        }
        public virtual bool IsRecipientInteracting()
        {
            if (ignoreRecipientJob) return Recipient.jobs?.curJob?.playerForced != true;
            return IsInteracting(Recipient);
        }
        protected virtual bool InteractionFinished()
        {
            if (ending) return true;
            if (!shouldCheckDuration) return false;
            // Date ran its course. Both pawns end on the same tick.
            int now = Find.TickManager.TicksGame;
            if (Started && now - StartInteractionTick >= durationTicks) return true;
            return false;
        }
        public abstract void ApplyOutcome(LordToil toil);
        protected abstract void RecordInteraction(List<RulePackDef> extraSentencePacks = null);
        public override void ExposeData()
        {
            Scribe_Values.Look(ref createdTick, "createdTick", -1);
            Scribe_References.Look(ref Initiator, "initiator");
            Scribe_References.Look(ref Recipient, "recipient");
            Scribe_Defs.Look(ref OwnedJob, "ownedJob");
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
            Scribe_Values.Look(ref shouldCheckBond, "shouldCheckBond", false);
            Scribe_Values.Look(ref drawNude, "drawNude", false);
            Scribe_Values.Look(ref ending, "ending", false);
            Scribe_Values.Look(ref shouldCheckDuration, "shouldCheckDuration", true);
            Scribe_Values.Look(ref ignoreRecipientJob, "ignoreRecipientJob", false);
        }
    }
}
