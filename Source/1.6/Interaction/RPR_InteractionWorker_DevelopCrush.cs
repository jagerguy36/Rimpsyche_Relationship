using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_DevelopCrush : InteractionWorker
    {
        private const float crushMaxOpinion = 40f;
        private const float baseSelectionWeight = 0.05f;
        public static int durationTick = DefOfRPR.RPR_Smitten.DurationTicks;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            //Already has a crush
            if (RPR_FlirtUtility.GetCrushPawnIdNumber(initiator) != -1) return 0f;
            var initPsyche = initiator.compPsyche();
            if (initPsyche?.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true) return 0f;
            //Currently has other romantic relationship
            if (RPR_Utility.AnyRomanticRelationExists(initPsyche, recipient)) return 0f;
            //Their casual relation went nowhere
            if (initPsyche.Relationship.WentNowhereWith(recipient)) return 0f;
            var ExistingRelationshipPressureFactor = RPR_FlirtUtility.DevelopingRelationshipPressureFactor(initiator, recipient, 0.25f);
            float baseRomanceSelectionChance = RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (baseRomanceSelectionChance == 0f) return 0f; //Needs to be abe to do vanilla romance to flirt at least.
            var initFlirtSelectionChance = RPR_FlirtUtility.AdjustSelectionWeightMaxOpinion(crushMaxOpinion, baseRomanceSelectionChance, initiator.relations.OpinionOf(recipient));
            Log.Message($"Smittend selection: {baseSelectionWeight} * {initFlirtSelectionChance} * {ExistingRelationshipPressureFactor} = {baseSelectionWeight * initFlirtSelectionChance * ExistingRelationshipPressureFactor}");
            return baseSelectionWeight * initFlirtSelectionChance * ExistingRelationshipPressureFactor;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var relationship = initiator.compPsyche().Relationship;
            relationship.crushEndTick = durationTick + Find.TickManager.TicksGame;
            relationship.crushPawnIdNumber = recipient.thingIDNumber;
            if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                letterLabel = "RPR_LetterLabelSmitten".Translate();
                letterText = "RPR_LetterSmitten".Translate(initiator.Named("INITIATOR"), recipient.Named("RECIPIENT")).Resolve();
                letterDef = LetterDefOf.PositiveEvent;
                lookTargets = new LookTargets(initiator, recipient);
            }
            return;
        }
    }
}
