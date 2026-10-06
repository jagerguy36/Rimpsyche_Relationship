using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_MakeoutLord : RPR_MakeoutLord
    {
        protected override RPR_MakeoutDef MakeoutDef => DefOfRPR.RPR_Hookup;
        public bool SexFlag = true;
        public RPR_Hookup_MakeoutLord() : base() { }
        public RPR_Hookup_MakeoutLord(Pawn initiator, Pawn recipient, JobDef ownedJob, string actName) : base(initiator, recipient, ownedJob)
        {
            logNameOverride = actName;
        }
        public override void ApplyOutcome(LordToil toil){}
    }
}
