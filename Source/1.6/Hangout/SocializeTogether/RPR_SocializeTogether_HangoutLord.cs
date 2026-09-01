using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SocializeTogether_HangoutLord : RPR_HangoutLord
    {
        private const int GatherTimeoutTicks = 2500;

        private RPR_DateKind kind;
        private Thing spot;
        private IntVec3 anchor = IntVec3.Invalid;
        private int durationTicks = 2500;

        private int createdTick = -1;
        private int startTick = -1;
        private bool initArrived, reciArrived;
        private bool ending;

        public RPR_DateKind Kind => kind;
        public Thing Spot => spot;
        public IntVec3 Anchor => (spot != null && spot.Spawned) ? spot.Position : anchor;
        public bool Started => startTick >= 0;
        public Pawn Other(Pawn p) => (p == Initiator) ? Recipient : Initiator;

        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_HSocializeTogether;

        public RPR_SocializeTogether_HangoutLord() { }

        public RPR_SocializeTogether_HangoutLord(Pawn initiator, Pawn recipient,
            RPR_DateKind kind, Thing spot, IntVec3 anchor) : base(initiator, recipient)
        {
            this.kind = kind;
            this.spot = spot;
            this.anchor = anchor;
            this.createdTick = Find.TickManager.TicksGame;
            this.durationTicks = Rand.RangeInclusive(2000, 3500);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref kind, "kind", RPR_DateKind.Relax);
            Scribe_Values.Look(ref anchor, "anchor", IntVec3.Invalid);
            Scribe_Values.Look(ref durationTicks, "durationTicks", 2500);
            Scribe_Values.Look(ref createdTick, "createdTick", -1);
            Scribe_Values.Look(ref startTick, "startTick", -1);
            Scribe_Values.Look(ref initArrived, "initArrived", false);
            Scribe_Values.Look(ref reciArrived, "reciArrived", false);
            Scribe_Values.Look(ref ending, "ending", false);
            Scribe_References.Look(ref spot, "spot");
        }

        protected override LordToil CreateMainLordToil() => new RPR_SocializeTogether_LordToil();

        public void Notify_Arrived(Pawn p)
        {
            if (p == Initiator) initArrived = true;
            else if (p == Recipient) reciArrived = true;
        }

        /// Called every tick by both gather toils. First call that sees both present starts the clock.
        public bool CheckDateStart()
        {
            if (startTick >= 0) return true;
            if (!initArrived || !reciArrived) return false;
            startTick = Find.TickManager.TicksGame;
            return true;
        }

        /// Idempotent. Ends both date jobs and flags the lord for teardown next tick.
        public void EndDate()
        {
            if (ending) return;
            ending = true;

            EndJobIfDate(Initiator);
            EndJobIfDate(Recipient);
        }

        private static void EndJobIfDate(Pawn p)
        {
            if (p?.jobs?.curJob == null) return;
            if (!IsDateJob(p.jobs.curJob.def)) return;
            p.jobs.EndCurrentJob(JobCondition.InterruptForced);
        }

        public static bool IsDateJob(JobDef def) =>
            def == DefOfRPR.RPR_DateSeated || def == DefOfRPR.RPR_DateWander;

        protected override bool ShouldBeCalledOff()
        {
            if (ending) return true;
            if (Initiator == null || Recipient == null) return true;
            if (Initiator.Dead || Recipient.Dead) return true;
            if (!Initiator.Spawned || !Recipient.Spawned) return true;
            if (Initiator.Map != Recipient.Map) return true;
            if (!Anchor.IsValid) return true;

            int now = Find.TickManager.TicksGame;

            // Someone never made it to the rendezvous.
            if (!Started && createdTick >= 0 && now - createdTick > GatherTimeoutTicks) return true;

            // Date ran its course. Both pawns end on the same tick.
            if (Started && now - startTick >= durationTicks) return true;

            // Poll for job loss instead of hooking finish actions — no re-entrancy.
            if (!IsOnDate(Initiator) || !IsOnDate(Recipient)) return true;

            return false;
        }

        private static bool IsOnDate(Pawn p) =>
            p.jobs?.curJob != null && IsDateJob(p.jobs.curJob.def);
    }
}
