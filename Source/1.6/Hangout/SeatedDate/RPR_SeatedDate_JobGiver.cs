using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SeatedDate_JobGiver : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            Log.Message("JobGiver trying to Give Job");
            if (pawn.GetLord()?.LordJob is RPR_SeatedDate_HangoutLord lordJob)
                lordJob.EndDate();
            return null;
        }
    }
}
