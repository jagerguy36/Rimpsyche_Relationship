using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_WatchTelevisionTogether_JobDriver : RPR_WatchBuilding_BaseDriver
    {
        private CompPowerTrader power;

        protected override void WatchTickAction(int delta)
        {
            power ??= TargetThingC.TryGetComp<CompPowerTrader>();
            if (power != null && !power.PowerOn)
            {
                EndJobWith(JobCondition.Incompletable);
                return;
            }
            base.WatchTickAction(delta);
        }
    }
}
