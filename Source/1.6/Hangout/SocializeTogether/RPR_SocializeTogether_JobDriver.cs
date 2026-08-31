using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SocializeTogether_JobDriver : JobDriver
    {
        private const TargetIndex FoodInd = TargetIndex.A;
        private const TargetIndex ChairInd = TargetIndex.B;
        private const TargetIndex TableInd = TargetIndex.C;

        private const int SocialTicks = 2500;
        private const int ChitchatInterval = 320;

        private int socialLeft = SocialTicks;

        private RPR_SocializeTogether_HangoutLord LordJob => pawn.GetLord()?.LordJob as RPR_SocializeTogether_HangoutLord;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref socialLeft, "socialLeft", SocialTicks);
        }

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.GetTarget(FoodInd), job, 1, job.count, null, errorOnFailed)
                && pawn.Reserve(job.GetTarget(ChairInd), job, 1, -1, null, errorOnFailed);
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOn(() => pawn.GetLord() == null);
            this.FailOnDestroyedOrNull(ChairInd);

            yield return Toils_Goto.GotoThing(FoodInd, PathEndMode.ClosestTouch)
                .FailOnDespawnedNullOrForbidden(FoodInd)
                .FailOnSomeonePhysicallyInteracting(FoodInd);
            yield return Toils_Ingest.PickupIngestible(FoodInd, pawn);

            // Mill around near the table until both are ready.
            Toil mingle = new Toil
            {
                defaultCompleteMode = ToilCompleteMode.Never,
                socialMode = RandomSocialMode.Normal
            };
            mingle.tickAction = () => {
                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(
                        pawn, job.GetTarget(TableInd).Cell, 4f,
                        (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p),
                        Danger.None);
                    if (c.IsValid) pawn.pather.StartPath(c, PathEndMode.OnCell);
                }
            };
            mingle.AddEndCondition(() =>
                LordJob != null && LordJob.CheckDineStart()
                    ? JobCondition.Succeeded
                    : JobCondition.Ongoing);
            yield return mingle;

            yield return Toils_Goto.GotoThing(ChairInd, PathEndMode.OnCell);
            yield return Toils_Ingest.ChewIngestible(pawn, 1.5f, FoodInd, TableInd);
            yield return Toils_Ingest.FinalizeIngest(pawn, FoodInd);

            Toil chat = new Toil
            {
                defaultCompleteMode = ToilCompleteMode.Never,
                socialMode = RandomSocialMode.SuperActive,
                handlingFacing = true
            };
            chat.tickAction = () => {
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || !partner.Spawned) { EndJobWith(JobCondition.Incompletable); return; }
                //pawn.rotationTracker.FaceTarget(partner);
                //pawn.GainComfortFromCellIfPossible();
                JoyUtility.JoyTickCheckEnd(pawn, JoyTickFullJoyAction.None);
                if (pawn.IsHashIntervalTick(320))
                    pawn.interactions.TryInteractWith(partner, InteractionDefOf.Chitchat);
            };
            yield return chat;
        }
    }
}
