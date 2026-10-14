using System.Collections.Generic;
using Verse;
using Verse.AI;


namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobDriver_GotoPawn : JobDriver
    {
        private Pawn TargetPawn => job.GetTarget(TargetIndex.A).Pawn;
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetPawn, job, 1, -1, null, errorOnFailed);
        }
        //TODO Decide if wait is better
        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.OnCell);
        }
    }
}
