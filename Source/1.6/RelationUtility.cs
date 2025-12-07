using LudeonTK;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RelationUtility
    {
        private static InteractionWorker RomanceWorkerInt;
        public static InteractionWorker RomanceWorker
        {
            get
            {
                RomanceWorkerInt ??= new InteractionWorker_RomanceAttempt();
                return RomanceWorkerInt;
            }
        }
        public static int GetCrushPawnIdNumber(Pawn pawn)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled != true) return -1;
            var sexuality = compPsyche.Sexuality;
            //Cache dirty
            if (sexuality.crushEndTick == -1)
            {
                var memories = pawn.needs.mood.thoughts.memories.Memories;
                for (int i = 0; i < memories.Count; i++)
                {
                    Thought_Memory thought_Memory = memories[i];
                    if (thought_Memory.def == DefOfRPR.RPR_Smitten && thought_Memory is Thought_MemorySocial socialThought && !socialThought.otherPawn.Dead)
                    {
                        var ticksLeft = socialThought.DurationTicks - socialThought.age;
                        sexuality.crushEndTick = Find.TickManager.TicksGame + ticksLeft;
                        sexuality.crushPawnIdNumber = socialThought.otherPawn.thingIDNumber;
                        return sexuality.crushPawnIdNumber;
                    }
                }
                //If no memory, then mark the current tick as the end tick.
                sexuality.crushEndTick = Find.TickManager.TicksGame;
                sexuality.crushPawnIdNumber = -1;
                return -1;
            }
            else if (sexuality.crushEndTick > Find.TickManager.TicksGame)
            {
                return sexuality.crushPawnIdNumber;
            }
            return -1;
        }
        public static bool AnyRomanticRelationExists(Pawn first, Pawn second)
        {
            //if (first.relations.DirectRelationExists(DefOfRPR.RPR_Lovebuddy, second)) return true;
            if (first.relations.DirectRelationExists(DefOfRPR.RPR_Sweetheart, second)) return true;
            if (first.relations.DirectRelationExists(DefOfRPR.RPR_Date, second)) return true;
            if (first.relations.DirectRelationExists(DefOfRPR.RPR_Lovefriend, second)) return true;
            return LovePartnerRelationUtility.LovePartnerRelationExists(first, second);
        }

        [DebugAction("Pawns", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void ReportCrush(Pawn pawn)
        {
            var crushIdNumber = GetCrushPawnIdNumber(pawn);
            if (crushIdNumber != -1)
            {
                Log.Message($"{pawn.Name} is crushing on someone with id: {crushIdNumber}");
                return;
            }
            Log.Message($"{pawn.Name} has no crush");
        }
    }
}
