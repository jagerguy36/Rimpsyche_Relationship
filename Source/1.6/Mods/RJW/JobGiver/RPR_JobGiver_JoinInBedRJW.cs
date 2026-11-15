using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RJW
{
    //a horny pawn at bedtime joins lover's bed
    public class RPR_JobGiver_JoinInBedRJW : RPR_JobGiver_GetRestJoinPartner
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn.InBed()) return null; //Our join never starts from a bed. Let doLovin handle it
            if (pawn.Drafted) return null; //This tree runs before vanilla's drafted orders
            if (pawn.jobs.jobQueue.Count > 0) return null; //Also before queued jobs
            if (GetPriority(pawn) <= 0f) return null; //Not bedtime
            Job job = base.TryGiveJob(pawn); //override_lovin on: Entry. Off: JoinInBedLovin.
            if (job?.def == DefOfRPR.RPR_JoinInBedEntry || job?.def == DefOfRPR.RPR_JoinInBedLovin) return job;
            return null;
        }
    }
}
