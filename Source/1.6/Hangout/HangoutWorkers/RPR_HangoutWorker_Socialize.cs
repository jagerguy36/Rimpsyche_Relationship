using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HangoutWorker_SocializeTogether : RPR_HangoutWorker
    {
        private JoyGiverDef lastJoyGiver;

        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        protected override bool CanDoThisNow(Pawn initiator, Pawn recipient)
        {
            return true;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient)
        {
            if (lastJoyGiver == null)
            {
                return false;
            }
            RPR_HangoutLord_SocializeTogether lordJob = new RPR_HangoutLord_SocializeTogether(initiator, recipient);
            LordMaker.MakeNewLord(initiator.Faction, lordJob, initiator.Map, new List<Pawn>(new Pawn[2] { initiator, recipient }));
            return true;
        }
    }

}
