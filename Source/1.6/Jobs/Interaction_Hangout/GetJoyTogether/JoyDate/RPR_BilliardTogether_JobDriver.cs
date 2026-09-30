using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_BilliardsTogether_JobDriver : RPR_JoyDate_JobDriver
    {
        private const TargetIndex PositionIndex = TargetIndex.B;
        private const int ShotDuration = 600;
        private const int CueSoundAt = 300;
        private int Delay = 0;
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (base.TryMakePreToilReservations(errorOnFailed))
            {
                if (LordJob.Initiator == pawn) Delay = 300;
                return pawn.ReserveSittableOrSpot(job.targetB.Cell, job, errorOnFailed);
            }
            return false;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.EndOnDespawnedOrNull(BuildingInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return MakeGatherToil(job.targetB.Cell);
            yield return MakeMillAroundToil(job.targetB.Cell);
            yield return Toils_Goto.GotoCell(job.targetB.Cell, PathEndMode.OnCell);
            yield return GetReadyAndWait(job.targetB.Cell);
            yield return Toils_Reserve.Release(PositionIndex);
            yield return Toils_General.DoAtomic(delegate
            {
                InitChatInterval();
            });
            yield return Toils_General.Wait(Delay, BuildingInd);
            Toil chooseCell = Toils_Misc.FindRandomAdjacentReachableCell(BuildingInd, TargetIndex.B);
            yield return chooseCell;
            yield return Toils_Reserve.Reserve(TargetIndex.B);
            Toil gotoShotPlace  = Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            gotoShotPlace.socialMode = RandomSocialMode.Off;
            yield return gotoShotPlace;
            yield return MakeShotToil();
            yield return Toils_Reserve.Release(TargetIndex.B);
            yield return Toils_Jump.Jump(chooseCell);
        }

        private Toil MakeShotToil()
        {
            Toil toil = ToilMaker.MakeToil("RPR_BilliardsShot");
            toil.defaultCompleteMode = ToilCompleteMode.Delay;
            toil.defaultDuration = ShotDuration;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.initAction = () =>
            {
                job.locomotionUrgency = LocomotionUrgency.Walk;
            };
            toil.tickIntervalAction = delegate (int delta)
            {
                Building building = JoyBuilding;
                if (building != null)
                    pawn.rotationTracker.FaceCell(building.OccupiedRect().ClosestCellTo(pawn.Position));

                if (ticksLeftThisToil + delta > CueSoundAt && ticksLeftThisToil <= CueSoundAt)
                    SoundDefOf.PlayBilliards.PlayOneShot(new TargetInfo(pawn.Position, pawn.Map));

                JoyAndChatTick(delta);
            };

            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
    }
}
