using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_Necking : RPR_MakeoutJobDriver
    {
        private const TargetIndex PartnerInd = TargetIndex.A;
        private const TargetIndex PositionInd = TargetIndex.B;
        private Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        private IntVec3 Position => job.GetTarget(PositionInd).Cell;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Necking for {pawn.LabelShort}. JobDef : {job.def.defName}");
            return pawn.Reserve(Partner, job, errorOnFailed: errorOnFailed);
            //return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PartnerInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return MakeGatherToil(Position, false);
            yield return MakeMillAroundToil(Position);
            yield return Toils_Goto.GotoCell(Position, PathEndMode.OnCell);
            yield return GetReadyAndWait(IntVec3.Invalid);
            Toil lovin = ToilMaker.MakeToil("Lovin");
            lovin.initAction = delegate
            {
                FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                //Nude Condition
                //if (pawn.GetLord()?.LordJob is RPR_MakeoutLord makeoutLord)
                //    makeoutLord.isExplicit = true;
            };
            lovin.defaultCompleteMode = ToilCompleteMode.Never;
            lovin.tickAction = delegate
            {
                if (pawn.IsHashIntervalTick(100))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            };
            yield return lovin;
        }
    }

}

