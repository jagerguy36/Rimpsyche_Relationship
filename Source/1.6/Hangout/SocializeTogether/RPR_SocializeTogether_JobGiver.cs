using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship.Hangout.SocializeTogether
{
    public class RPR_Date_JobGiver : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            if (pawn.GetLord()?.LordJob is RPR_SocializeTogether_HangoutLord lordJob)
                lordJob.EndDate();
            return null;
        }
    }
}
