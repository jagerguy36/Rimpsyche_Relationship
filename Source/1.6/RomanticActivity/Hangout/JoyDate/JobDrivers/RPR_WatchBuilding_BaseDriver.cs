using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_WatchBuilding_BaseDriver : RPR_JoyDate_JobDriver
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
            Toil toil = ToilMaker.MakeToil("RPR_WatchBuilding");
            toil.AddPreTickIntervalAction(WatchTickAction);
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            if (TargetThingC.def.building != null && TargetThingC.def.building.effectWatching != null)
            {
                toil.WithEffect(() => TargetThingC.def.building.effectWatching, EffectTargetGetter);
            }
            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
            LocalTargetInfo EffectTargetGetter()
            {
                return TargetThingC.OccupiedRect().RandomCell + IntVec3.North.RotatedBy(TargetThingC.Rotation);
            }
        }
        protected virtual void WatchTickAction(int delta)
        {
            pawn.rotationTracker.FaceCell(base.TargetC.Cell);
            pawn.GainComfortFromCellIfPossible(delta);
            JoyAndChatTick(delta);
        }
    }
}
