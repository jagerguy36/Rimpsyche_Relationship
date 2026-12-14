using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HoopstoneTogether_JobDriver : RPR_WatchBuilding_BaseDriver
    {
        private const int StoneThrowInterval = 400;

        protected override void WatchTickAction(int delta)
        {
            if (pawn.IsHashIntervalTick(StoneThrowInterval, delta))
            {
                FleckMaker.ThrowStone(pawn, base.TargetC.Cell);
            }
            base.WatchTickAction(delta);
        }
    }
}
