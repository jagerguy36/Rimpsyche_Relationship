using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobDriver_JoinInBedEntry : JobDriver //For sex mod job handover, so that we run their driver and make the pawn share the bed after.
    {
        private const TargetIndex PartnerInd = TargetIndex.A;
        private const TargetIndex BedInd = TargetIndex.B;
        private Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        private Building_Bed Bed => (Building_Bed)(Thing)job.GetTarget(BedInd);

        public override string GetReport()
        {
            return "RPR_JoinInBedWaiting".Translate(Partner.Named("PARTNER"));
        }
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(Partner, job, 1, 0, null, errorOnFailed)) return false;
            if (!pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed)) return false;
            pawn.compPsyche()?.TryClaimBusy();
            AddFinishAction(_ => pawn.compPsyche()?.ReleaseBusy());
            return true;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PartnerInd);
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnForbidden(BedInd);
            this.FailOn(() => !Partner.health.capacities.CanBeAwake);
            this.KeepLyingDownOnSharedBed(BedInd);

            Toil handOver = ToilMaker.MakeToil("RPR_JoinInBedHandOver");
            handOver.initAction = delegate
            {
                if (!RPR_BedJoiningUtility.StartJoinInBedSex(pawn, Partner, Bed))
                    EndJobWith(JobCondition.Incompletable);
            };
            handOver.defaultCompleteMode = ToilCompleteMode.Instant;
            Toil approach = ToilMaker.MakeToil("RPR_ApproachPartnerBed");
            approach.initAction = delegate
            {
                pawn.pather.StartPath(Bed, PathEndMode.Touch);
            };
            approach.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            approach.FailOn(() =>
            {
                Job partnerJob = Partner.CurJob;
                return partnerJob?.def != JobDefOf.LayDown || partnerJob.GetTarget(TargetIndex.A).Thing != Bed;
            });
            yield return approach;
            Toil wait = ToilMaker.MakeToil("RPR_JoiningPartnerInBed");
            wait.defaultCompleteMode = ToilCompleteMode.Delay;
            wait.defaultDuration = 2500;
            wait.socialMode = RandomSocialMode.Normal;
            wait.FailOn(() =>
            {
                if (ticksLeftThisToil <= 0) return true;
                Job partnerJob = Partner.CurJob;
                return partnerJob?.def != JobDefOf.LayDown || partnerJob.GetTarget(TargetIndex.A).Thing != Bed;
            });
            wait.initAction = () =>
            {
                job.locomotionUrgency = LocomotionUrgency.Amble;
            };
            wait.tickIntervalAction = delegate (int delta)
            {
                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, Bed.Position, 4f, (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p), Danger.None);
                    if (c.IsValid && c != pawn.Position)
                    {
                        pawn.pather.StartPath(c, PathEndMode.OnCell);
                    }
                }
            };
            wait.tickAction = delegate
            {
                if (!Partner.pather.Moving && Partner.CurrentBed() == Bed)
                    ReadyForNextToil();
            };
            yield return wait;
            yield return handOver;
        }
    }
}
