using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.Sound;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_BilliardsTogether_JobDriver : RPR_JoyDate_JobDriver
    {
        private const int ShotDuration = 600;
        private const int CueSoundAt = 300;
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            if (base.TryMakeActivityReservations(errorOnFailed))
            {
                Log.Message("got passed the base called");
                return pawn.ReserveSittableOrSpot(LocationCell, job, errorOnFailed);
            }
            return false;
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return MakeGatherToil(LocationCell);
            yield return MakeMillAroundToil(LocationCell);
            yield return Toils_Goto.GotoCell(LocationCell, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(LocationCell);
            yield return Toils_Reserve.Release(LocationInd);
            yield return MakeInitChatIntervalToil();
            Toil waitToil = Toils_General.Wait(0, AdditionalInd);
            waitToil.AddPreInitAction(() => ticksLeftThisToil = isInitiator ? 300 : 0);
            waitToil.socialMode = RandomSocialMode.Off;
            yield return waitToil;
            Toil chooseCell = Toils_Misc.FindRandomAdjacentReachableCell(AdditionalInd, LocationInd);
            yield return chooseCell;
            yield return Toils_Reserve.Reserve(LocationInd);
            Toil gotoShotPlace = Toils_Goto.GotoCell(LocationInd, PathEndMode.OnCell);
            gotoShotPlace.socialMode = RandomSocialMode.Off;
            gotoShotPlace.tickIntervalAction = delegate (int delta)
            {
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                    pawn.interactions.TryInteractWith(Partner, DefOfRimpsyche.Rimpsyche_StartConversation);
            };
            yield return gotoShotPlace;
            yield return MakeShotToil();
            yield return Toils_Reserve.Release(LocationInd);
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
