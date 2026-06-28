using LudeonTK;
using RimWorld;
using System.Collections.Generic;
using UnityEngine;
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
        // public static float OpinionFactorCustom(float opinion, float maxPoint) 
        // {
        //     if (opinion < maxPoint)
        //         return (opinion * (100 - maxPoint)) / (maxPoint * (maxPoint-5)) + 1f; //x(x-5)/(100-x)
        //     else
        //         return 1 / opinion;
        // }
        // public static float OpinionFactor50(float opinion)
        // {
        //     if (opinion < 50f)
        //         return opinion / 45f + 1f;
        //     else
        //         return 1 / opinion;
        // }
        // public statif float OpinionFactor75(float opinion)
        // {
        //     if (opinion < 75f)
        //         return opinion / 210f + 1f;
        //     else
        //         return 1 / opinion;
        // }
        
        // Adjust Selection Weight so that its opinion factor becomes max at 50
        public static float AdjustSelectionWeightMaxOpinion(float targetMax, float SelectionWeight, float opinion)
        {
            // Filtering out SelectionWeight == 0f means opinion is at least 5.
            if (opinion < targetMax)
                return SelectionWeight * 95f / (targetMax - 5f);
            else
                return SelectionWeight * 95f / (opinion - 5f);
        }
        
        // Adjust Selection Chance so that its opinion factor becomes max at 50
        public static float AdjustSuccessChanceMaxOpinion(float targetMax, float SuccessChance, float opinion)
        {
            // SuccessChance does Clamp01, and Adjustments are only meant to boost at lower opinion.
            // So if it is already 1 (maximum), there is no operation to be done.
            if (SuccessChance >= 1f)
                return 1f;

            // Filtering out SuccessChance == 0f means opinion is at least 5.
            if (opinion < targetMax)
                return Mathf.Clamp01(SuccessChance * 95f / (targetMax - 5f));
            else
                return Mathf.Clamp01(SuccessChance * 95f / (opinion - 5f));
        }

        public static int GetCrushPawnIdNumber(Pawn pawn)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled != true) return -1;
            var sexuality = compPsyche.Sexuality;
            //Never accessed since save loaded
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
        public static bool AnyRomanticRelationExists(Pawn first, Pawn second, bool includeLovebuddy = false)
        {
            var directRelations = first.relations.DirectRelations;
            HashSet<int> relationshipHashset;
            if (includeLovebuddy) relationshipHashset = RelationDB.LoveRelationsHash;
            else relationshipHashset = RelationDB.NonBuddyLoveRelationsHash;
            for (int i = 0; i < directRelations.Count; i++)
            {
                DirectPawnRelation directPawnRelation = directRelations[i];
                if (directPawnRelation.otherPawn == second && relationshipHashset.Contains(directPawnRelation.def.shortHash))
                {
                    return true;
                }
            }
            return false;
        }
        public static float GetConvoScore(Pawn pawn, Pawn otherPawn, out int convoCount)
        {
            var memories = pawn.needs.mood.thoughts.memories.Memories;
            float convoOpinion = 0f;
            convoCount = 0;
            for (int i = 0; i < memories.Count; i++)
            {
                var mem = memories[i];
                if (mem.otherPawn == otherPawn && mem is Thought_MemoryPostDefined mpd)
                {
                    convoOpinion += mpd.opinionOffset;
                    convoCount += 1;
                }
            }
            if (convoCount == 0)
                return 0f;
            return convoOpinion * (0.5f + 0.05f * convoCount) / convoCount;
        }
        public static bool ShouldShutDown(Pawn shutdowner, Pawn courter)
        {
            int count = 0;
            var memories = courter.needs.mood.thoughts.memories.Memories;
            for (int i = 0; i < memories.Count; i++)
            {
                Thought_Memory thought_Memory = memories[i];
                if (thought_Memory.def == ThoughtDefOf.RebuffedMyRomanceAttempt && thought_Memory.otherPawn == shutdowner)
                {
                    count += 1;
                }
            }
            if (count >= 3)
                return true;
            return false;
        }
        public static bool WouldHookUp(Pawn pawn, Pawn otherPawn)
        {
            return true;
        }
        public static bool HookUp(Pawn pawn, Pawn otherPawn)
        {
            return true;
        }
    }
}
