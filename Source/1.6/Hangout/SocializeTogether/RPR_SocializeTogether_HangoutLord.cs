using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SocializeTogether_HangoutLord: RPR_HangoutLord
    {
        public enum DineMode { Undecided, Seated, Standing }
        private DineMode mode = DineMode.Undecided;
        private int dineStartTick = -1;
        public DineMode Mode => mode;

        public Building initChair;
        public Building reciChair;
        private bool initArrived = false;
        private bool reciArrived = false;
        public Thing Table => table;
        private Thing table;


        public IntVec3 Anchor => (table != null && table.Spawned) ? table.Position : fallbackSpot;
        public Pawn Other(Pawn p) => (p == Initiator) ? Recipient : Initiator;

        public RPR_SocializeTogether_HangoutLord()
        {
        }

        public RPR_SocializeTogether_HangoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient)
        {
            //durationTicks = Rand.RangeInclusive(5000, 15000);
        }
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_HSocializeTogether;
        protected override LordToil CreateMainLordToil()
        {
            //return new LordToil_SocializeTogether(Initiator, Recipient, initChair, reciChair, table);
        }
        protected override bool ShouldBeCalledOff()
        {
            return false;
        }
        public bool CheckDineStart()
        {
            if (dineStartTick >= 0) return true;
            if (!AllArrived()) return false;

            mode = (initChair != null && initChair.Spawned && reciChair != null && reciChair.Spawned)
                ? DineMode.Seated
                : DineMode.Standing;
            dineStartTick = Find.TickManager.TicksGame;
            return true;
        }
        public bool TryClaimChair(Pawn p, out Building chair)
        {
            chair = null;
            if (table == null || !table.Spawned) return false;

            Building mine = (p == Initiator) ? initChair : reciChair;
            Building theirs = (p == Recipient) ? reciChair : initChair;

            if (mine != null && mine.Spawned && p.CanReserve(mine)) { chair = mine; return true; }

            foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(table))
            {
                Building b = cell.GetEdifice(table.Map);
                if (b == null || b.def.building?.isSittable != true) continue;
                if (b == theirs) continue;
                if (!p.CanReserve(b) || !p.CanReach(b, PathEndMode.OnCell, Danger.Deadly)) continue;

                if (p == Initiator) initChair = b; else reciChair = b;
                chair = b;
                return true;
            }
            return false;
        }
        private bool AllArrived()
        {
            return initArrived && reciArrived;
        }

        public void Notify_Failed(Pawn p) => lord?.Notify_PawnLost(p, PawnLostCondition.Undefined);
        public void Notify_Arrived(Pawn p)
        {
            if(p == Initiator) initArrived = true;
            else if(p == Recipient) reciArrived = true;
        }

    }
}
