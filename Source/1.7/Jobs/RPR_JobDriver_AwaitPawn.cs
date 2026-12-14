using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;


namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobDriver_AwaitPawn : JobDriver
    {
        private const int MaxWaitTicks = 2500;
        private JobDef awaitedJobDef;
        private Pawn TargetPawn => job.GetTarget(TargetIndex.A).Pawn;
        public override void Notify_Starting()
        {
            base.Notify_Starting();
            awaitedJobDef = TargetPawn.CurJobDef;
        }
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(TargetPawn, job, 1, -1, null, errorOnFailed);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(TargetIndex.A);
            // Stop waiting if they're no longer coming for us.
            this.FailOn(() => TargetPawn.CurJobDef != awaitedJobDef || TargetPawn.CurJob?.targetA.Thing != pawn);
            Toil wait = ToilMaker.MakeToil("RPR_AwaitPawn");
            wait.defaultCompleteMode = ToilCompleteMode.Delay;
            wait.defaultDuration = MaxWaitTicks;
            wait.socialMode = RandomSocialMode.Off;
            wait.handlingFacing = true;
            wait.initAction = () => pawn.pather.StopDead();
            wait.tickIntervalAction = delta => pawn.rotationTracker.FaceTarget(TargetPawn);
            yield return wait;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref awaitedJobDef, "awaitedJobDef");
        }
    }
}
