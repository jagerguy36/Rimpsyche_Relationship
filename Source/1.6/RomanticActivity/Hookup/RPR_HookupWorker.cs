using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HookupWorker
    {
        public RPR_HookupDef hookupDef;

        public abstract float SelectionWeight(Pawn initiator, Pawn recipient);
        //EntryPoint
        public abstract bool TryExecute(Pawn initiator, Pawn recipient);
    }
}
