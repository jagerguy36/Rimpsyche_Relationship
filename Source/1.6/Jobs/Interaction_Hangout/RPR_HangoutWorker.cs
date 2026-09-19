using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutWorker
    {
        public RPR_HangoutDef hangoutDef;

        public abstract float SelectionWeight(Pawn initiator, Pawn recipient);
        //EntryPoint
        public abstract bool TryExecute(Pawn initiator, Pawn recipient, bool isRomantic=false, bool isDate=false);
    }
}
