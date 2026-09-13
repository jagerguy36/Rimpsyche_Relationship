using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JoyDate_HangoutLord : RPR_HangoutLord
    {
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_JoyDateHangout;
        public RPR_JoyDate_HangoutLord() : base() { }
        public RPR_JoyDate_HangoutLord(Pawn initiator, Pawn recipient, string actName) : base(initiator, recipient)
        {
            durationTicks = Rand.RangeInclusive(2000, 3500);
            logNameOverride = actName;
        }
        protected override void AddJobs()
        {
            OwnJobDefs.Add(DefOfRPR.RPR_GameOfUrTogether);
            OwnJobDefs.Add(DefOfRPR.RPR_ChessTogether);
            OwnJobDefs.Add(DefOfRPR.RPR_BilliardsTogether);
        }
    }
}
