using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_RelaxTogether_JobDriver : RPR_SeatedDate_JobDriver
    {
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            if (!base.TryMakeActivityReservations(errorOnFailed)) return false;
            return true;
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return MakeGatherToil(ChairSeatCell);
            yield return MakeMillAroundToil(ChairSeatCell);
            yield return Toils_Goto.GotoCell(ChairSeatCell, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(ChairSeatCell);
            yield return MakeInitChatIntervalToil();
            yield return MakeSocializeToil(IntVec3.Invalid);
        }
    }
}
