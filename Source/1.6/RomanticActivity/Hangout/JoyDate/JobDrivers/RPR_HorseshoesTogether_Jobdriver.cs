using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HorseshoesTogether_Jobdriver : RPR_WatchBuilding_BaseDriver
    {
        private const int HorseshoeThrowInterval = 400;

        protected override void WatchTickAction(int delta)
        {
            if (pawn.IsHashIntervalTick(HorseshoeThrowInterval, delta))
            {
                FleckMaker.ThrowHorseshoe(pawn, base.TargetC.Cell);
            }
            base.WatchTickAction(delta);
        }
    }
}
