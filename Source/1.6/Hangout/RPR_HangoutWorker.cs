using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HangoutWorker
    {
        public RPR_HangoutDef hangoutDef;

        public virtual float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        protected virtual bool CanDoThisNow(Pawn initiator, Pawn recipient)
        {
            return true;
        }
        //EntryPoint
        public virtual bool TryExecute(Pawn initiator, Pawn recipient)
        {
            return true;
        }
    }
}
