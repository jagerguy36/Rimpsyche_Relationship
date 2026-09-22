using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_InteractionUtility
    {
        public const int RainCheckValidTick = 5 * 60000; //A raincheck holds for 5 days
        public const int QuadrumTick = 15 * 60000;
        public const int YearTick = 60 * 60000;
        public const float HangoutBaseConstant = 1f;
        public static float GetHangoutSuccessChance(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            float convoScore = RPR_FlirtUtility.GetConvoScore(initiator, recipient, out _);

            //If they are dating
            List<DirectPawnRelation> directRelations = initiator.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (directRelations[i].def == DefOfRPR.RPR_Date && directRelations[i].otherPawn == recipient)
                {
                    int datedTick = Find.TickManager.TicksGame - directRelations[i].startTicks;
                    float datedPeriodFactor = datedTick / YearTick;
                    Log.Message($"Hangout Chance case for Dates. Dated for {datedTick / 60000:F2} days.");
                    return datedPeriodFactor * (1f - (1f / (Mathf.Max(convoScore, 4f) - 3f)));
                }
            }

            //Else
            float flirtedScore = RPR_FlirtUtility.GetFlirtScore(initiator, recipient);
            float initRelationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float reciRelationship = Mathf.Min(1.1f, 1f + reciPsyche.Sexuality.GetRelationshipWith(initiator)); //1~1.1
            return initRelationship * reciRelationship * (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f)));
        }
        public static float GetMakeOfficialChance(Pawn initiator, Pawn recipient)
        {
            float convoScore = RPR_FlirtUtility.GetConvoScore(initiator, recipient, out _);
            List<DirectPawnRelation> directRelations = initiator.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (directRelations[i].def == DefOfRPR.RPR_Date && directRelations[i].otherPawn == recipient)
                {
                    int datedTick = Find.TickManager.TicksGame - directRelations[i].startTicks;
                    float datedPeriodFactor = datedTick / YearTick;
                    return datedPeriodFactor * (1f - (1f / (Mathf.Max(convoScore, 4f) - 3f)));
                }
            }
            return 0f;
        }
        public static bool HasValidRaincheck(Pawn initiator, CompPsyche initPsyche, Pawn recipient, CompPsyche reciPsyche)
        {
            Log.Message($"HasValidRaincheck called");
            var curTick = Find.TickManager.TicksGame;
            var initCheck = initPsyche.Sexuality.TryGetRainCheck(recipient);
            Log.Message($"{initiator.LabelShort}'s check : {initCheck} (curtick: {curTick})");
            if (curTick < initCheck)
            {
                Log.Message($"{initiator.LabelShort} had raincheck at {initCheck} (curtick: {curTick})");
                return true;
            }
            var reciCheck = reciPsyche.Sexuality.TryGetRainCheck(initiator);
            Log.Message($"{recipient.LabelShort}'s check : {reciCheck} (curtick: {curTick})");
            if (curTick < reciCheck)
            {
                Log.Message($"{recipient.LabelShort} had raincheck at {reciCheck} (curtick: {curTick})");
                return true;
            }
            return false;
        }
        public static bool CanEverDoActivities(Pawn initiator, Pawn recipient)
        {
            if (initiator == null || recipient == null || initiator == recipient) return false;
            if (initiator.Faction?.IsPlayer != true || recipient.Faction?.IsPlayer != true) return false;
            return true;
        }
        public static bool CanDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (initiator.lord != null || recipient.lord != null) return false;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche == null || reciPsyche == null) return false;
            if (60000 < initPsyche.Sexuality.TicksSinceLastHangout) return false;
            if (60000 < reciPsyche.Sexuality.TicksSinceLastHangout) return false;
            if (initiator.mindState?.duty?.def == DutyDefOf.TravelOrLeave || recipient.mindState?.duty?.def == DutyDefOf.TravelOrLeave) return false;
            if (!PawnCanBeInterrupted(initiator) || !PawnCanBeInterrupted(recipient)) return false;
            if (!PawnHealthyEnough(initiator) || !PawnHealthyEnough(recipient)) return false;
            return true;
        }
        public static bool CanEverDoActivitiesNow(Pawn initiator, Pawn recipient)
        {
            if (!CanEverDoActivities(initiator, recipient)) return false;
            return CanDoActivitiesNow(initiator, recipient);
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
        public static bool WouldHookUp(Pawn pawn, Pawn otherPawn)
        {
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
        public static void ApplySuccessfulHangoutRelationshipOutcome(Pawn initiator, Pawn recipient)
        {
            Log.Message("ApplySuccessfulHangoutRelationshipOutcome");
            var initPsyche = initiator.compPsyche();
            initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef);
            Log.Message($"relationDef: {relationDef?.defName}");
            if (relationDef == null)
            {
                Log.Message("relationDef null case");
                Messages.Message("Became Sweethearts", MessageTypeDefOf.NeutralEvent);
                RPR_FlirtUtility.MakeSweetHearts(initiator, recipient);
            }
            //Add sweetheart or date relationship
            else if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                Log.Message("relationDef sweetheart case");
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            }
            else if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                Log.Message("relationDef lovebuddy case");
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            }
            else if (relationDef == DefOfRPR.RPR_Date)
            {
                Log.Message("relationDef dating case");
                Messages.Message("Made it official", MessageTypeDefOf.NeutralEvent);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Date, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            }
        }
        public static void ApplyMakeoutRelationshipOutcome(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef) && relationDef != DefOfRPR.RPR_Sweetheart)
                return;

            if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                Log.Message("Become Lovebuddy or Dates");
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
                initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            }
            else if (Rand.Value < 1f)// RelationUtility.GetHookupSuccessChance(Initiator, Recipient)
            {
                Log.Message("Become Lovebuddy or Dates");
                RPR_FlirtUtility.MakeLoveBuddies(initiator, recipient);
            }
        }
    }
}
