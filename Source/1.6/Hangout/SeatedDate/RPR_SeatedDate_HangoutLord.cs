using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SeatedDate_HangoutLord : RPR_HangoutLord
    {
        private const int GatherTimeoutTicks = 2500;
        private static readonly HashSet<JobDef> SeatedDateDefs = [DefOfRPR.RPR_DineTogether, DefOfRPR.RPR_DrinkTogether, DefOfRPR.RPR_RelaxTogether, DefOfRPR.RPR_DateWander];

        private int durationTicks = 2500;
        private int createdTick = -1;
        private int startTick = -1;
        private bool initArrived;
        private bool reciArrived;
        private bool initSatDown;
        private bool reciSatDown;
        private bool ending;
        public bool Started => startTick >= 0;
        public Pawn Other(Pawn p) => (p == Initiator) ? Recipient : Initiator;

        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_SeatedDateHangout;

        public RPR_SeatedDate_HangoutLord() { }

        public RPR_SeatedDate_HangoutLord(Pawn initiator, Pawn recipient, string actName) : base(initiator, recipient)
        {
            createdTick = Find.TickManager.TicksGame;
            durationTicks = Rand.RangeInclusive(2000, 3500);
            logNameOverride = actName;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref durationTicks, "durationTicks", 2500);
            Scribe_Values.Look(ref createdTick, "createdTick", -1);
            Scribe_Values.Look(ref startTick, "startTick", -1);
            Scribe_Values.Look(ref initArrived, "initArrived", false);
            Scribe_Values.Look(ref reciArrived, "reciArrived", false);
            Scribe_Values.Look(ref initSatDown, "initSatDown", false);
            Scribe_Values.Look(ref reciSatDown, "reciSatDown", false);
            Scribe_Values.Look(ref ending, "ending", false);
        }

        protected override LordToil CreateMainLordToil() => new RPR_SeatedDate_LordToil();

        public void Notify_Arrived(Pawn p)
        {
            if (p == Initiator) initArrived = true;
            else if (p == Recipient) reciArrived = true;
        }
        public void Notify_SatDown(Pawn p)
        {
            Log.Message($"Notify_SatDown registered for {p.LabelShort}");
            if (p == Initiator) initSatDown = true;
            else if (p == Recipient) reciSatDown = true;
        }
        public bool CheckBothNearSpot()
        {
            if (!initArrived || !reciArrived) return false;
            return true;
        }

        /// Called every tick by both gather toils. First call that sees both present starts the clock.
        public bool CheckDateStart()
        {
            if (startTick >= 0) return true;
            if (!initSatDown || !reciSatDown) return false;
            Log.Message("CheckDateStart registered start tick");
            startTick = Find.TickManager.TicksGame;
            return true;
        }

        /// Idempotent. Ends both date jobs and flags the lord for teardown next tick.
        public void EndDate()
        {
            Log.Message("EndDate called");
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

        public static bool IsDateJob(JobDef def) => SeatedDateDefs.Contains(def);
        protected override bool ShouldBeCalledOff()
        {
            if (base.ShouldBeCalledOff()) return true;
            int now = Find.TickManager.TicksGame;

            // Someone never made it to the rendezvous in time.
            if (!Started && createdTick >= 0 && now - createdTick > GatherTimeoutTicks) return true;

            // Poll for job loss instead of hooking finish actions — no re-entrancy.
            if (!IsOnDate(Initiator) || !IsOnDate(Recipient)) return true;

            return false;
        }
        protected override bool DateFinished()
        {
            if (ending) return true;
            int now = Find.TickManager.TicksGame;
            // Date ran its course. Both pawns end on the same tick.
            if (Started && now - startTick >= durationTicks) return true;

            return false;
        }

        private static bool IsOnDate(Pawn p) => p.jobs?.curJob != null && IsDateJob(p.jobs.curJob.def);
    }
}
