using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_MakeoutLord : RPR_MakeoutLord
    {
        protected override RPR_MakeoutDef MakeoutDef => DefOfRPR.RPR_Hookup;
        public bool SexFlag = true;
        public RPR_Hookup_MakeoutLord() : base() { }
        public RPR_Hookup_MakeoutLord(Pawn initiator, Pawn recipient, string actName) : base(initiator, recipient)
        {
            logNameOverride = actName;
        }
        protected override void AddJobs()
        {
            foreach(var jobDef in RelationshipDatabase.HookupJobDefs)
            {
                OwnJobDefs.Add(jobDef);
            }
        }
        public override void ApplyOutcome(LordToil toil){}
    }
}
