using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_Interaction_JobDriver : JobDriver
    {
        protected const float ArrivalRadius = 5f;
        protected RPR_InteractionLord LordJob => pawn.GetLord()?.LordJob as RPR_InteractionLord;

        /// Walk to the rendezvous.
        protected Toil MakeGatherToil(IntVec3 destination, bool reserve=true)
        {
            Toil toil = ToilMaker.MakeToil("MakeGatherToil");
            toil.initAction = delegate
            {
                Pawn actor = toil.actor;
                if (reserve)
                {
                    actor.ReserveSittableOrSpot(destination, actor.CurJob);
                    actor.Map.pawnDestinationReservationManager.Reserve(actor, actor.CurJob, destination);
                }
                actor.pather.StartPath(destination, PathEndMode.Touch);
            };
            toil.defaultCompleteMode = ToilCompleteMode.PatherArrival;
            return toil;
        }
        /// Sit down on the table.
        protected Toil GetReadyAndWait(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_GetReadyAndWait");
            toil.initAction = delegate
            {
                Log.Message($"GetReadyAndWait initiated for {pawn.LabelShort}");
                if (LordJob == null)
                {
                    Log.Message($"lj is null for {GetActor().LabelShort}");
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                LordJob.Notify_Ready(pawn);
                pawn.pather.StopDead();
            };
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            if (destination.IsValid)
            {
                toil.handlingFacing = true;
                toil.tickAction = delegate
                {
                    if (LordJob == null)
                    {
                        Log.Message($"lj is null for {GetActor().LabelShort}");
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    pawn.rotationTracker.FaceTarget(destination);
                    if (LordJob.CheckForStart())
                        pawn.jobs.curDriver.ReadyForNextToil();
                };
            }
            else
            {
                toil.tickAction = delegate
                {
                    if (LordJob == null)
                    {
                        Log.Message($"lj is null for {GetActor().LabelShort}");
                        EndJobWith(JobCondition.Incompletable);
                        return;
                    }
                    if (LordJob.CheckForStart())
                        pawn.jobs.curDriver.ReadyForNextToil();
                };
            }
            return toil;
        }


        /// Walk to the rendezvous and mill about until both pawns have arrived.
        protected Toil MakeMillAroundToil(IntVec3 destination)
        {
            Toil toil = ToilMaker.MakeToil("RPR_MillAround");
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
                if (pawn.Position.InHorDistOf(destination, ArrivalRadius))
                {
                    LordJob.Notify_Arrived(pawn);
                }

                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
                {
                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, destination, 4f, (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p), Danger.None);
                    if (c.IsValid && c != pawn.Position)
                    {
                        pawn.Map.pawnDestinationReservationManager.Reserve(pawn, job, c);
                        pawn.pather.StartPath(c, PathEndMode.OnCell);
                    }
                }
                if (LordJob?.CheckBothNearSpot() ?? false)
                {
                    job.locomotionUrgency = LocomotionUrgency.Sprint;
                    pawn.jobs.curDriver.ReadyForNextToil();
                }
            };
            return toil;
        }
        protected Toil EndLord()
        {
            return Toils_General.DoAtomic(delegate
            {
                LordJob.EndInteraction();
            });
        }
    }
}
