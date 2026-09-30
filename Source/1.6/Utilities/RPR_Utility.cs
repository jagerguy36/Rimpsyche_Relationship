using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_Utility
    {
        private static InteractionWorker_RomanceAttempt RomanceWorkerInt;
        public static InteractionWorker_RomanceAttempt RomanceWorker
        {
            get
            {
                RomanceWorkerInt ??= new InteractionWorker_RomanceAttempt();
                return RomanceWorkerInt;
            }
        }

        public static bool HasMemoryOf(Pawn pawn, Pawn other, ThoughtDef def)
        {
            List<Thought_Memory> memories = pawn.needs?.mood?.thoughts?.memories?.Memories;
            if (memories == null) return false;

            for (int i = 0; i < memories.Count; i++)
            {
                if (memories[i].def == def && memories[i].otherPawn == other)
                    return true;
            }
            return false;
        }
        public static void RemoveMemoryBothWays(Pawn a, Pawn b, ThoughtDef def)
        {
            a.needs?.mood?.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(def, b);
            b.needs?.mood?.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(def, a);
        }

    }
}
