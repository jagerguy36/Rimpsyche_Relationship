using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_SeatedDate_JobDriver : RPR_HangoutDriver
    {
        protected IntVec3 ChairSeatCell => job.GetTarget(LocationInd).Cell;
        // Scribed
        protected Thing table = null;
        protected Thing chair = null;

        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_SeatedDateHangout;
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Relax date for {pawn.LabelShort}. JobDef : {job.def.defName}");
            var queue = job.GetTargetQueue(TargetIndex.B);
            if (!queue.NullOrEmpty())
                table = queue[0].Thing;
            if (table == null) return false;
            Building edifice = ChairSeatCell.GetEdifice(pawn.Map);
            if (edifice != null) chair = edifice;
            if (!pawn.ReserveSittableOrSpot(ChairSeatCell, job)) return false;
            return true;
        }
        protected override void SetupConditions()
        {
            this.AddEndCondition(() => (table == null || !table.Spawned || table.Map != pawn.Map) ? JobCondition.Incompletable : JobCondition.Ongoing);
            if (chair != null) this.AddEndCondition(() => (chair == null || !chair.Spawned || chair.Map != pawn.Map) ? JobCondition.Incompletable : JobCondition.Ongoing);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref table, "table");
            Scribe_References.Look(ref chair, "chair");
        }
    }
}
