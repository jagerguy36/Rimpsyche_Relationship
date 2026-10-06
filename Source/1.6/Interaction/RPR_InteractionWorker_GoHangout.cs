using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_GoHangout : InteractionWorker
    {
        private const float BaseWeight = 0.01f; //Kind words base chance.
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            if (initiator.lord?.LordJob as RPR_InteractionLord != null) return 0;
            if (recipient.lord?.LordJob as RPR_InteractionLord != null) return 0;

            TimeAssignmentDef initSchedule = initiator.timetable?.CurrentAssignment;
            float scheduleFactor;
            if (initSchedule == TimeAssignmentDefOf.Joy) scheduleFactor = 1f;
            else if (initSchedule == TimeAssignmentDefOf.Anything) scheduleFactor = 0.4f;
            else return 0f;

            TimeAssignmentDef reciSchedule = recipient.timetable?.CurrentAssignment;
            if (reciSchedule != TimeAssignmentDefOf.Joy && reciSchedule != TimeAssignmentDefOf.Anything) return 0f;

            //Couples go through flirting
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out _)) return 0f;
            //Raincheck should be covered by Flirt interaction.
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche)) return 0f;
            float weight = BaseWeight * scheduleFactor;

            Need_Joy joy = initiator.needs?.joy;
            if (joy != null)
            {
                weight *= Mathf.InverseLerp(1f, 0.15f, joy.CurLevel);
                if (joy.tolerances.BoredOf(JoyKindDefOf.Social)) return 0f;
            }

            float opinion = initiator.relations.OpinionOf(recipient);
            if (opinion < 0f) return 0f;
            var HangoutLowbound = initPsyche.Evaluate(RelationshipFormula.RPR_HangoutLowbound);
            weight *= Mathf.Lerp(HangoutLowbound, 1f, Mathf.InverseLerp(0f, 40f, opinion));
            weight *= initPsyche.Evaluate(RelationshipFormula.RPR_FriendlyHangoutFactor);

            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient)) return 0f;
            return weight;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var reciPsyche = recipient.compPsyche();
            if (Rand.Value < AcceptanceChance(initiator, recipient, reciPsyche))
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipHangoutReject);
                return;
            }

            bool started = RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, false)
                        || RPR_MingleTogether_HangoutWorker.TryStartMingle(initiator, recipient, false);

            if (started)
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipHangoutAccept);
            }
            else if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                Messages.Message("RPR_MingleFailed".Translate(initiator.Named("PAWN1"), recipient.Named("PAWN2")),
                    new LookTargets(initiator, recipient), MessageTypeDefOf.NeutralEvent, historical: false);
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipHangoutNothingToDo);
            }
        }
        public static float AcceptanceChance(Pawn initiator, Pawn recipient, CompPsyche reciPsyche)
        {
            float chance = Mathf.InverseLerp(-30f, 30f, recipient.relations.OpinionOf(initiator));
            if (chance <= 0f) return 0f;

            Need_Joy joy = recipient.needs?.joy;
            if (joy != null)
            {
                chance *= Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(0.9f, 0.3f, joy.CurLevel));
                if (joy.tolerances.BoredOf(JoyKindDefOf.Social)) chance *= 0.5f;
            }

            chance *= reciPsyche.Evaluate(RelationshipFormula.RPR_FriendlyHangoutFactor);
            return Mathf.Clamp(chance, 0f, 0.95f);
        }

    }
}
