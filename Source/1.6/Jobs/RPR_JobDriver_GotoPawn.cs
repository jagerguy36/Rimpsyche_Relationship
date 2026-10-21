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

    public class RPR_JobDriver_AwaitPawn : JobDriver
    {
        private const int MaxWaitTicks = 2500;
        private Pawn Approacher => job.GetTarget(TargetIndex.A).Pawn;
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetPawn, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            // Stop waiting if they're no longer coming for us.
            this.FailOn(() => Approacher.CurJob?.targetA.Thing != pawn);
            Toil wait = ToilMaker.MakeToil("RPR_AwaitPawn");
            wait.defaultCompleteMode = ToilCompleteMode.Delay;
            wait.defaultDuration = MaxWaitTicks;
            wait.socialMode = RandomSocialMode.Off;
            wait.handlingFacing = true;
            wait.initAction = () => pawn.pather.StopDead();
            wait.tickIntervalAction = delta => pawn.rotationTracker.FaceTarget(Approacher);
            yield return wait;
        }
    }
}
