using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{

    public class RPR_MingleTogether_HangoutLord : RPR_HangoutLord
    {
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_MingleHangout;

        public RPR_MingleTogether_HangoutLord() : base() { }

        public RPR_MingleTogether_HangoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient)
        {
            // Same as seated dates — duration drives how many conversations feed the score.
            durationTicks = Rand.RangeInclusive(2000, 3500);
            logNameOverride = "Mingle";
        }

        protected override void AddJobs()
        {
            OwnJobDefs.Add(DefOfRPR.RPR_MingleTogether);
        }
    }
}