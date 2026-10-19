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
            if (initPsyche?.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche?.Enabled != true) return 0f;

            if (initPsyche.IsBusy) return 0f;
            if (reciPsyche.IsBusy) return 0f;

            float scheduleFactor = RPR_InteractionUtility.PawnHangoutScheduleFactor(initiator);
            if (scheduleFactor == 0f) return 0f;
            if (!RPR_InteractionUtility.PawnScheduleAlright(recipient)) return 0f;

            //Couples go through flirting
            if (initPsyche.TryGetRomanticRelationDef(recipient, out _)) return 0f;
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
            if (weight <= 0f) return 0f;
            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient)) return 0f;
            return weight;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (Rand.Value < AcceptanceChance(initiator, recipient, reciPsyche))
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_HangoutReject);
                return;
            }

            bool started = RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, false)
                        || RPR_MingleDate_HangoutWorker.TryStartMingle(initiator, recipient, false);

            if (started)
            {
                RPR_InteractionUtility.NotifyActivityGiven(initPsyche, reciPsyche);
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_HangoutAccept);
            }
            else if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                Messages.Message("RPR_MingleFailed".Translate(initiator.Named("PAWN1"), recipient.Named("PAWN2")),
                    new LookTargets(initiator, recipient), MessageTypeDefOf.NeutralEvent, historical: false);
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_HangoutNothingToDo);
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
