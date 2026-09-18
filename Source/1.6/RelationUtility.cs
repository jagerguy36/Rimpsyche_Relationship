using LudeonTK;
using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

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
        // Adjust Selection Weight so that its opinion factor becomes max at 50
        public static float AdjustSelectionWeightMaxOpinion(float targetMax, float SelectionWeight, float opinion)
        {
            // SelectionWeight = OpinionFactor * OtherRomanceFactors
            // OpinionFactor = (opinion-5f)/95f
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
        public static float GetSexdrive(Pawn pawn)
        {
            return 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn); //바닐라: Flat hill (0 > 1 > 1 > 0.2) 페널티로만 작용.
        }
        public static float GetSexNeed(Pawn pawn)
        {
            return 1f;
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
        public static DirectPawnRelation ExistingMostLikedJoinBedRel(Pawn p, bool allowDead)
        {
            if (!p.RaceProps.IsFlesh)
            {
                return null;
            }

            DirectPawnRelation directPawnRelation = null;
            int num = int.MinValue;
            List<DirectPawnRelation> directRelations = p.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if ((allowDead || !directRelations[i].otherPawn.Dead) && (directRelations[i].def == DefOfRPR.RPR_Date || directRelations[i].def == DefOfRPR.RPR_Lovefriend))
                {
                    int num2 = p.relations.OpinionOf(directRelations[i].otherPawn);
                    if (directPawnRelation == null || num2 > num)
                    {
                        directPawnRelation = directRelations[i];
                        num = num2;
                    }
                }
            }

            return directPawnRelation;
        }
        public static (float, float, float, float) GetRomanceScores(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche, out int convoCount)
        {
            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = GetConvoScore(initiator, recipient, out convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            //TODO: Sexdrive should be extracted to a public method so that it can be patched if RJW or Intimacy is loaded
            float initSexdrive = 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb (* sexdrive)
            //Need should also affect this, so that desperate pawns prefer steamy
            float steamyScore = 5f * initSexdrive * steamyFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)

            //Relationship
            float relationMult = 1f;
            if (reciPsyche.Sexuality.TryGetRomanticRelationDef(initiator, out var relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.2f;
            }
            relationMult *= DevelopingRelationshipPressureFactor(initiator, recipient);

            //Success Chance (Uses recipient's factors)
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float flirtedScore = GetFlirtScore(initiator, recipient);
            float sweetBase = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f))) * reciSweetFactor; //--> 5: 0.375~[0.5]~0.625 | 8: 0.6~[0.8]~1 
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));

            //Vanilla: Use baseRomSuccessChance / otherPawn's liberalFactor, sexDrive
            //RJW/Intimacy: use their own system value like need level, their own appraisal in place of "LovinTick etc"
            float steamyBase = 1f;
            float steamySuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, steamyBase);
            if (steamySuccessChance > 0f)
                steamySuccessChance = AdjustSuccessChanceMaxOpinion(50f, steamySuccessChance, recipient.relations.OpinionOf(initiator));
            return (sweetScore, steamyScore, sweetSuccessChance * relationMult, steamySuccessChance * relationMult);
        }
        public const float HangoutBaseConstant = 1f;
        public static float GetHangoutSuccessChance(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            //convoScore after Hangout
            float convoScore = GetConvoScore(initiator, recipient, out _);
            float flirtedScore = GetFlirtScore(initiator, recipient);
            float baseChance = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f)));
            //InitChance
            float initRelationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float reciRelationship = Mathf.Min(1.1f, 1f + reciPsyche.Sexuality.GetRelationshipWith(initiator)); //1~1.1
            return HangoutBaseConstant * initRelationship * reciRelationship * baseChance;
        }
        public static bool CanEverDoActivities(Pawn initiator, Pawn recipient)
        {
            if (initiator == null || recipient == null || initiator == recipient) return false;
            if (initiator.Faction?.IsPlayer != true || recipient.Faction?.IsPlayer != true) return false;
            return true;
        }
        public static bool CanDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (initiator.GetLord() != null || recipient.GetLord() != null) return false;
            if (initiator.mindState?.duty?.def == DutyDefOf.TravelOrLeave || recipient.mindState?.duty?.def == DutyDefOf.TravelOrLeave) return false;
            if (!PawnCanBeInterrupted(initiator) || !PawnCanBeInterrupted(recipient)) return false;
            if (!PawnHealthyEnough(initiator) || !PawnHealthyEnough(recipient)) return false;
            return true;
        }
        public static bool CanEverDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (!CanEverDoActivities(initiator, recipient)) return false;
            if (initiator.GetLord() != null || recipient.GetLord() != null) return false;
            if (initiator.mindState?.duty?.def == DutyDefOf.TravelOrLeave || recipient.mindState?.duty?.def == DutyDefOf.TravelOrLeave) return false;
            if (!PawnCanBeInterrupted(initiator) || !PawnCanBeInterrupted(recipient)) return false;
            if (!PawnHealthyEnough(initiator) || !PawnHealthyEnough(recipient)) return false;
            return true;
        }
        public static bool PawnCanBeInterrupted(Pawn pawn)
        {
            if (pawn.Drafted || pawn.InMentalState) return false;
            if (pawn.jobs?.curJob is Job curJob)
            {
                if (curJob.playerForced || !RelationshipDatabase.InterruptibleJobHashSet.Contains(curJob.def.shortHash)) return false;
            }
            return true;
        }
        private const float PainThreshold = 0.3f;
        private const float BleedThreshold = 0.1f;
        public static bool PawnHealthyEnough(Pawn pawn)
        {
            if (pawn == null) return false;
            if (pawn.Dead || pawn.Dead || pawn.Suspended) return false;
            if (pawn.IsBurning()) return false;
            if (pawn.health?.State != PawnHealthState.Mobile) return false;
            if (pawn.health.hediffSet.BleedRateTotal > BleedThreshold) return false;
            if (pawn.health.hediffSet.PainTotal >= PainThreshold) return false;
            if (HealthAIUtility.ShouldSeekMedicalRest(pawn)) return false;
            return true;
        }
        public static bool CanDoLovinNow(Pawn initiator, Pawn recipient)
        {
            if (!PawnCanLoveNow(initiator) || !PawnCanLoveNow(recipient)) return false;
            return true;
        }
        public static bool PawnCanLoveNow(Pawn pawn)
        {
            return true;
        }
        private static readonly List<(RPR_HangoutDef def, float weight)> hangoutCandidates = new();
        public static bool TryExecuteHangout(Pawn initiator, Pawn recipient, bool isRomantic = false)
        {
            hangoutCandidates.Clear();
            foreach (var hangout in DefDatabase<RPR_HangoutDef>.AllDefsListForReading)
            {
                float weight = Mathf.Max(0f, hangout.Worker.SelectionWeight(initiator, recipient));
                if (weight > 0f) hangoutCandidates.Add((hangout, weight));
            }
            while (hangoutCandidates.Count > 0)
            {
                var chosen = hangoutCandidates.RandomElementByWeight(x => x.weight);
                if (chosen.def.Worker.TryExecute(initiator, recipient, isRomantic))
                {
                    hangoutCandidates.Clear();
                    return true;
                }
                hangoutCandidates.Remove(chosen);
            }
            hangoutCandidates.Clear();
            return false;
        }
        private static readonly List<(RPR_MakeoutDef def, float weight)> makeoutCandidates = new();
        public static bool TryExecuteMakeout(Pawn initiator, Pawn recipient)
        {
            makeoutCandidates.Clear();
            foreach (var makeout in DefDatabase<RPR_MakeoutDef>.AllDefsListForReading)
            {
                float weight = Mathf.Max(0f, makeout.Worker.SelectionWeight(initiator, recipient));
                if (weight > 0f) makeoutCandidates.Add((makeout, weight));
            }
            while (makeoutCandidates.Count > 0)
            {
                var chosen = makeoutCandidates.RandomElementByWeight(x => x.weight);
                if (chosen.def.Worker.TryExecute(initiator, recipient))
                {
                    makeoutCandidates.Clear();
                    return true;
                }
                makeoutCandidates.Remove(chosen);
            }
            makeoutCandidates.Clear();
            return false;
        }
        public static void GiveMemorySocial(Pawn rejected, Pawn rejecter, ThoughtDef def, float factor = 1f)
        {
            var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(def.ThoughtClass);
            letDownThought.def = def;
            letDownThought.Init();
            if (factor != 1f)
            {
                letDownThought.opinionOffset *=factor;
                letDownThought.durationTicksOverride = (int)(letDownThought.def.durationDays * 60000f * factor);
                letDownThought.moodOffset = (int)(letDownThought.moodOffset * factor);
            }
            Log.Message($"GiveMemorySocial called with {factor}. {letDownThought.opinionOffset} -> {letDownThought.opinionOffset * factor}");
            rejected.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, rejecter);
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
        public static bool MakeSweetHearts(Pawn initiator, Pawn recipient)
        {

            return false;
        }

        public static bool HasAvailablePartnerSlot(Pawn pawn)
        {
            return new HistoryEvent(pawn.GetHistoryEventForLoveRelationCountPlusOne(), pawn.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo();
        }
        // Relationship Pressure.
        // The initiator's pressure is applied during selection chance calculation, deter the interaction itself from firing
        // The recipient's pressure is applied during success chance calculation, makes it unlikely to be successful
        public static float DevelopingRelationshipPressureFactor(Pawn first, Pawn second)
        {
            var directRelations = first.relations.DirectRelations;
            HashSet<int> relationshipHashset = [DefOfRPR.RPR_Date.shortHash,DefOfRPR.RPR_Sweetheart.shortHash,DefOfRPR.RPR_Lovebuddy.shortHash];
            float factorBase = 0f;
            for (int i = 0; i < directRelations.Count; i++)
            {
                DirectPawnRelation directPawnRelation = directRelations[i];
                if (relationshipHashset.Contains(directPawnRelation.def.shortHash))
                {
                    if (directPawnRelation.otherPawn == second) return 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Date) factorBase += 1f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Sweetheart) factorBase += 0.5f;
                    else if (directPawnRelation.def == DefOfRPR.RPR_Lovebuddy) factorBase += 0.2f;
                }
            }
            return 1f / (1f + 3f  * factorBase);
        }
        private static List<DirectPawnRelation> tmpExistingLovePartners = new List<DirectPawnRelation>();
        public static List<DirectPawnRelation> ExistingLovePartners(Pawn pawn, bool allowDead = true)
        {
            tmpExistingLovePartners.Clear();
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed || allowDead))
                {
                    tmpExistingLovePartners.Add(directRelations[i]);
                }
            }
            return tmpExistingLovePartners;
        }


        //TODO
        public static void CleanUpRelationships(Pawn pawn)
        {
            //Check for relationship.
            //Clean up based on the criteria (SH 30 days Date 30 Days, LB last HU 30 days)
            //Criteria controllable in the setting
            return;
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
        public static float GetFlirtScore(Pawn pawn, Pawn otherPawn)
        {
            var memories = pawn.needs.mood.thoughts.memories.Memories;
            float flirtedOpinion = 0f;
            for (int i = 0; i < memories.Count; i++)
            {
                var mem = memories[i];
                if (mem.otherPawn == otherPawn && RelationshipDatabase.FlirtedOpinionThoughtsHash.Contains(mem.def.shortHash) && mem is Thought_MemorySocial ms)
                    flirtedOpinion += ms.opinionOffset;
            }
            return flirtedOpinion * 0.05f;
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
