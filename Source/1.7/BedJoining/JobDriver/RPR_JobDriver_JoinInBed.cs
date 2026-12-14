using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobDriver_JoinInBed : JobDriver_LayDown
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(Bed, job, Bed.SleepingSlotsCount, 0, null, errorOnFailed);
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            yield return RPR_BedJoiningUtility.GotoBedAndJoin(BedOrRestSpotIndex).FailOn(() => pawn.Downed && !pawn.health.CanCrawl && !Bed.OccupiedRect().Contains(pawn.Position));
            yield return RPR_BedJoiningUtility.LayDownAsJoiner(BedOrRestSpotIndex, LookForOtherJobs, CanSleep, CanRest);
        }
    }
}
