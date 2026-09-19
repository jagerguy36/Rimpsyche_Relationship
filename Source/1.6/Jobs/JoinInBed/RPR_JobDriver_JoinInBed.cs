using RimWorld;
using System.Collections.Generic;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobDriver_JoinInBed : JobDriver_LayDown
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            if (!pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed))
            {
                return false;
            }
            return true;
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return RPR_LovinUtilitiy.GotoBedAndJoin(BedOrRestSpotIndex);
            yield return RPR_LovinUtilitiy.LayDownJoined(BedOrRestSpotIndex, LookForOtherJobs, CanSleep, CanRest);
        }
    }
}
