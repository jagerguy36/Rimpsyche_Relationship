using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_ChessTogether_JobDriver : RPR_JoyDate_JobDriver
    {
        private const TargetIndex SeatIndex = TargetIndex.B;
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message("TryMakePreToilReservations called");
            if (base.TryMakePreToilReservations(errorOnFailed))
            {
                Log.Message("got passed the base called");
                return pawn.ReserveSittableOrSpot(job.targetB.Cell, job, errorOnFailed);
            }
            return false;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.EndOnDespawnedOrNull(BuildingInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return Toils_General.DoAtomic(delegate
            {
                Log.Message("logged condition");
            });
            yield return MakeGatherToil(job.GetTarget(SeatIndex).Cell);
            yield return MakeMillAroundToil(job.GetTarget(SeatIndex).Cell);
            yield return Toils_Goto.GotoCell(job.GetTarget(SeatIndex).Cell, PathEndMode.OnCell);
            yield return GetReadyAndWait(job.GetTarget(SeatIndex).Cell);
            yield return Toils_General.DoAtomic(delegate
            {
                InitChatInterval();
            });
            yield return MakePlayGameToil();
        }

        private Toil MakePlayGameToil()
        {
            Toil toil = ToilMaker.MakeToil("RPR_PlayBuildingGame");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.tickIntervalAction = delegate (int delta)
            {
                pawn.rotationTracker.FaceTarget(JoyBuilding);
                pawn.GainComfortFromCellIfPossible(delta);
                JoyAndChatTick(delta);
            };

            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
    }
}
