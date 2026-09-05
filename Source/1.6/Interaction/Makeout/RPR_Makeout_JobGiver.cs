using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Makeout_JobGiver : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            Log.Message("JobGiver trying to Give Job");
            if (pawn.GetLord()?.LordJob is RPR_MakeoutLord lordJob)
                lordJob.EndMakeout();
            return null;
        }
    }
}
