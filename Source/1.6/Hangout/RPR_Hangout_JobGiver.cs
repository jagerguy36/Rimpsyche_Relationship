using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hangout_JobGiver : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            Log.Message("JobGiver trying to Give Job");
            if (pawn.GetLord()?.LordJob is RPR_HangoutLord lordJob)
                lordJob.EndDate();
            return null;
        }
    }
}
