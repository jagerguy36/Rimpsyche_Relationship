using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_AskToMoveIn : InteractionWorker
    {
        private const float BaseSelectionWeight = 0.4f; //Same as a marriage proposal
        private const float BaseAcceptanceChance = 0.9f;
        private const float ChildAcceptanceFloor = 0.75f;
        private const int DaysInYear = 60;
        private const float DaysInYearFloat = (float)DaysInYear;

        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            DirectPawnRelation rel = initiator.relations.GetDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            if (rel == null) return 0f;
            var initPsyche = initiator.compPsyche();
            if (initPsyche?.Enabled != true || recipient.compPsyche()?.Enabled != true) return 0f;
            if (RPR_Utility.HasMemoryOf(initiator, recipient, DefOfRPR.RPR_MoveInDeclined)) return 0f;

            float days = (Find.TickManager.TicksGame - rel.startTicks) / 60000f;
            float w = BaseSelectionWeight;
            w *= Mathf.InverseLerp(5f, DaysInYearFloat, days); //Lovefriends typically takes about a year to move in
            w *= Mathf.InverseLerp(0f, 60f, initiator.relations.OpinionOf(recipient));
            if (recipient.relations.OpinionOf(initiator) < 0) w *= 0.3f;
            w *= initPsyche.Evaluate(RimpsycheDatabase.CommitmentAskFactor); //0.61~1.51
            HediffWithTarget hediffWithTarget = (HediffWithTarget)initiator.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.PsychicLove);
            if (hediffWithTarget != null && hediffWithTarget.target == recipient)
            {
                w *= 10f;
            }
            if (RPR_Utility.IsCarryingChildOf(initiator, recipient) || RPR_Utility.IsCarryingChildOf(recipient, initiator)) w *= 3f;
            foreach (Pawn child in initiator.relations.Children)
            {
                if (child.DevelopmentalStage.Baby() && !child.Dead && recipient.relations.Children.Contains(child))
                {
                    w *= 2f;
                    break;
                }
            }
            Log.Message($"{initiator.LabelShort} -> {recipient.LabelShort} | movein weight: {w}");
            return w;
        }

        public static float AcceptanceChance(Pawn initiator, Pawn recipient)
        {
            DirectPawnRelation rel = initiator.relations.GetDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            if (rel == null) return 0f;
            float days = (Find.TickManager.TicksGame - rel.startTicks) / 60000f;
            float chance = BaseAcceptanceChance * recipient.compPsyche().Evaluate(RimpsycheDatabase.CommitmentAcceptFactor) * Mathf.InverseLerp(-20f, 60f, recipient.relations.OpinionOf(initiator));
            chance *= Mathf.InverseLerp(5f, 30f, days);
            bool haveChildTogether = RPR_Utility.IsCarryingChildOf(initiator, recipient) || RPR_Utility.IsCarryingChildOf(recipient, initiator);
            foreach (Pawn child in initiator.relations.Children)
            {
                if (child.DevelopmentalStage.Baby() && !child.Dead && recipient.relations.Children.Contains(child))
                {
                    haveChildTogether = true;
                    break;
                }
            }
            if (haveChildTogether) chance = Mathf.Lerp(ChildAcceptanceFloor, 1f, chance);
            if (RPR_Utility.HasMemoryOf(recipient, initiator, ThoughtDefOf.CheatedOnMe)) chance *= 0.2f;
            return Mathf.Clamp01(chance);
        }

        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;

            bool accepted = Rand.Chance(AcceptanceChance(initiator, recipient));
            Log.Message($"{initiator.LabelShort} -> {recipient.LabelShort} | movein chance: {AcceptanceChance(initiator, recipient)}, accepted:{accepted}");

            if (accepted)
            {
                initiator.relations.RemoveDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
                initiator.relations.AddDirectRelation(PawnRelationDefOf.Lover, recipient);

                RPR_Utility.RemoveMemoryBothWays(initiator, recipient, DefOfRPR.RPR_MoveInDeclined);
                LovePartnerRelationUtility.TryToShareBed(initiator, recipient);
                RPR_Utility.TryOfferJoinForRomance(initiator, recipient, "RPR_LetterJoinOfferLover");
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_MoveInAccepted);
                if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
                {
                    letterText = ("RPR_LetterMovedIn").Translate(initiator.Named("INITIATOR"), recipient.Named("RECIPIENT"));
                    letterLabel = "RPR_LetterLabelMovedIn".Translate();
                    letterDef   = LetterDefOf.PositiveEvent;
                    lookTargets = new LookTargets(initiator, recipient);
                }
            }
            else
            {
                initiator.needs.mood?.thoughts.memories.TryGainMemory(DefOfRPR.RPR_MoveInDeclined, recipient);
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_MoveInDeclined);
            }
        }
    }
}
