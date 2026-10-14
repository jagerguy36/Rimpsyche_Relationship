using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JoyDate_HangoutLord : RPR_HangoutLord
    {
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_JoyDateHangout;
        public RPR_JoyDate_HangoutLord() : base() { }
        public RPR_JoyDate_HangoutLord(Pawn initiator, Pawn recipient, JobDef ownedJob, string actName) : base(initiator, recipient, ownedJob)
        {
            durationTicks = Rand.RangeInclusive(2000, 3500);
            logNameOverride = actName;
        }
    }
}
