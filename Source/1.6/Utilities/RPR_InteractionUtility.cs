using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_InteractionUtility
    {
        public const float HangoutBaseConstant = 1f;
        public static float GetHangoutSuccessChance(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return 0f;
            //convoScore after Hangout
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out _);
            float flirtedScore = RelationUtility.GetFlirtScore(initiator, recipient);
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
    }
}
