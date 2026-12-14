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
            if (!RimpsycheRelationshipSettings.RPR_UseFriendlyHangout) return 0f;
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
            if (initPsyche.TryGetRomanticRelationDef(recipient, out var romRelation) && romRelation != DefOfRPR.RPR_Lovebuddy) return 0f;
            //Raincheck should be covered by Flirt interaction.
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche)) return 0f;
            float weight = BaseWeight * RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance * scheduleFactor;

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
            return weight;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var reciPsyche = recipient.compPsyche();
            if (!Rand.Chance(AcceptanceChance(initiator, recipient, reciPsyche)))
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_HangoutReject);
                Find.PlayLog.Add(new PlayLogEntry_Interaction(DefOfRPR.RPR_Interaction_Hangout, initiator, recipient, extraSentencePacks));
                return;
            }
            if (!RPR_InteractionUtility.CanHangoutNow(initiator, recipient))
            {
                ShareFriendlyMoment(initiator, recipient, extraSentencePacks);
                return;
            }
            else if (RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, HangoutKind.Friendly) || RPR_MingleDate_HangoutWorker.TryStartMingle(initiator, recipient, HangoutKind.Friendly))
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_HangoutAccept);
            }
            else
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_HangoutNothingToDo);
            }
            //StartHangout skips vanilla's log entry, so the hangout log is written here.
            Find.PlayLog.Add(new PlayLogEntry_Interaction(DefOfRPR.RPR_Interaction_Hangout, initiator, recipient, extraSentencePacks));
        }
        public static void ShareFriendlyMoment(Pawn initiator, Pawn recipient, List<RulePackDef> packs)
        {
            RPR_Utility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FriendlyMoment);
            RPR_Utility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FriendlyMoment);
            Find.PlayLog.Add(new PlayLogEntry_Interaction(DefOfRPR.RPR_Interaction_FriendlyMoment, initiator, recipient, packs));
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
