using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HangoutLord_SocializeTogether: RPR_HangoutLord
    {
        public Thing initChair;
        public Thing reciChair;
        public Thing table;
        public RPR_HangoutLord_SocializeTogether()
        {
        }

        public RPR_HangoutLord_SocializeTogether(Pawn initiator, Pawn recipient) : base(initiator, recipient)
        {
            //durationTicks = Rand.RangeInclusive(5000, 15000);
        }
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_HSocializeTogether;
        protected override LordToil CreateMainLordToil()
        {
            //return new LordToil_SocializeTogether(Initiator, Recipient, initChair, reciChair, table);
        }
        protected override bool ShouldBeCalledOff()
        {
            return false;
        }

    }
}
