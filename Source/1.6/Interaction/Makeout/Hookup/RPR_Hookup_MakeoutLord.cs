using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_MakeoutLord : RPR_MakeoutLord
    {
        protected override RPR_MakeoutDef MakeoutDef => DefOfRPR.RPR_Hookup;
        public RPR_Hookup_MakeoutLord() : base() { }
        public RPR_Hookup_MakeoutLord(Pawn initiator, Pawn recipient, string actName) : base(initiator, recipient)
        {
            durationTicks = Rand.RangeInclusive(1250, 2500);
            logNameOverride = actName;
        }
        protected override void AddJobs()
        {
            foreach(var jobDef in RelationshipDatabase.HookupJobDefs)
            {
                OwnJobDefs.Add(jobDef);
            }
        }
    }
}
