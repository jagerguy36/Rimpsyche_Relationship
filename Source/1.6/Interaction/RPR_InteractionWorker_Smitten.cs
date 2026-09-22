using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_Smitten : InteractionWorker
    {
        public static int durationTick = DefOfRPR.RPR_Smitten.DurationTicks;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            //Already has a crush
            if (RPR_FlirtUtility.GetCrushPawnIdNumber(initiator) != -1) return 0f;
            //Currently has other romantic relationship
            //TODO: Polyamorous ideology support
            if (RPR_FlirtUtility.AnyRomanticRelationExists(initiator, recipient)) return 0f;
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            float RomanceSelectionChance = RPR_FlirtUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            float initOpinion = initiator.relations.OpinionOf(recipient);
            float opinionMult = Mathf.InverseLerp(0f, 50f, initOpinion);
            return RomanceSelectionChance * opinionMult;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var sexuality = initiator.compPsyche().Sexuality;
            sexuality.crushEndTick = durationTick + Find.TickManager.TicksGame;
            sexuality.crushPawnIdNumber = recipient.thingIDNumber;
            if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                letterLabel = "LetterLabelSmitten".Translate();
                letterText = "LetterSmitten".Translate(initiator.Named("INITIATOR"), recipient.Named("RECIPIENT")).Resolve();
                letterDef = LetterDefOf.PositiveEvent;
                lookTargets = new LookTargets(initiator, recipient);
            }
            return;
        }
    }
}
