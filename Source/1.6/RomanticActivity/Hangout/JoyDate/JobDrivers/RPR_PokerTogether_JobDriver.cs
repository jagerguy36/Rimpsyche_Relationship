using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_PokerTogether_JobDriver : RPR_JoyDate_JobDriver
    {
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message("TryMakeActivityReservations called");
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
            yield return MakeInitChatIntervalToil();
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
            toil.WithEffect(() => EffecterDefOf.PlayPoker, () => TargetThingC.OccupiedRect().ClosestCellTo(pawn.Position));
            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
    }
}
