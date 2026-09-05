using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SeatedDate_HangoutLord : RPR_HangoutLord
    {
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_SeatedDateHangout;
        public RPR_SeatedDate_HangoutLord() : base() { }
        public RPR_SeatedDate_HangoutLord(Pawn initiator, Pawn recipient, string actName) : base(initiator, recipient)
        {
            durationTicks = Rand.RangeInclusive(2000, 3500);
            logNameOverride = actName;
        }
        protected override void AddJobs()
        {
            OwnJobDefs.Add(DefOfRPR.RPR_DineTogether);
            OwnJobDefs.Add(DefOfRPR.RPR_DrinkTogether);
            OwnJobDefs.Add(DefOfRPR.RPR_RelaxTogether);
        }
    }
}
