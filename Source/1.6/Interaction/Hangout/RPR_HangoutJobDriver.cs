using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutJobDriver : JobDriver
    {
        protected const int ChitchatInterval = 320;
        protected const float ArrivalRadius = 5f;
        protected RPR_SeatedDate_HangoutLord LordJob => pawn.GetLord()?.LordJob as RPR_SeatedDate_HangoutLord;

        /// Walk to the rendezvous.
        protected Toil MakeGatherToil(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("MakeGatherToil");
            toil.initAction = delegate
            {
                Pawn actor = toil.actor;
                actor.ReserveSittableOrSpot(destination, actor.CurJob);
                actor.Map.pawnDestinationReservationManager.Reserve(actor, actor.CurJob, destination);
                actor.pather.StartPath(destination, PathEndMode.OnCell);
            };
            toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            return toil;
        }

        /// Walk to the rendezvous and mill about until both pawns have arrived.
        protected Toil MakeMillAroundToil(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_DateMillAround");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.socialMode = RandomSocialMode.Normal;
            toil.initAction = () =>
            {
                job.locomotionUrgency = LocomotionUrgency.Amble;
            };
            toil.tickIntervalAction = delegate (int delta)
            {
                if (LordJob == null)
                {
                    Log.Message($"lj is null for {GetActor().LabelShort}");
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (pawn.Position.InHorDistOf(destination, ArrivalRadius)) {
                    LordJob.Notify_Arrived(pawn);
                }

                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, destination, 4f, (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p),  Danger.None);
                    if (c.IsValid && c != pawn.Position)
                        pawn.pather.StartPath(c, PathEndMode.OnCell);
                }
                if (LordJob?.CheckBothNearSpot() ?? false)
                {
                    job.locomotionUrgency = LocomotionUrgency.Sprint;
                    pawn.jobs.curDriver.ReadyForNextToil();
                }
            };
            return toil;
        }

        /// Sit down on the table.
        protected Toil MakeSitDownAndWait(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_DateSitDownAndWait");
            toil.initAction = delegate
            {
                Log.Message($"MakeSitDownAndWait initiated for {pawn.LabelShort}");
                LordJob.Notify_SatDown(pawn);
                pawn.pather.StopDead();
            };
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.tickAction = delegate
            {
                pawn.rotationTracker.FaceTarget(destination);
                if (LordJob?.CheckDateStart() ?? false)
                {
                    pawn.jobs.curDriver.ReadyForNextToil();
                }
            };
            return toil;
        }

        /// Shared social behaviour. Never self-completes — the lord decides when it's over.
        protected Toil MakeSocializeToil(IntVec3 faceSpot)
        {
            Toil toil = ToilMaker.MakeToil("RPR_DateSocialize");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.tickIntervalAction = delegate (int delta)
            {
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || partner.Dead || !partner.Spawned)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (faceSpot.IsValid) pawn.rotationTracker.FaceCell(faceSpot);
                else pawn.rotationTracker.FaceTarget(partner);

                pawn.GainComfortFromCellIfPossible(delta);
                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);

                if (pawn.IsHashIntervalTick(ChitchatInterval, delta))
                    pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
            };
            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
    }
}
