using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_Flirt : InteractionWorker
    {
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            //If it's between lovers, then based on 


            //If it's between strangers, 

            float RomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (RomanceSelectionChance == 0f) return 0f;

            float crushFactor = 1f;
            int crushId = RelationUtility.GetCrushPawnIdNumber(initiator);
            //Already has a crush
            if (crushId != -1)
            {
                //More likely to flirt with the crush
                if (crushId == recipient.thingIDNumber) crushFactor = 2f;
                //Less likely to flirt with someone other than the crush
                else crushFactor = 0.05f;
            }
            float initOpinion = initiator.relations.OpinionOf(recipient);
            float opinionMult = Mathf.InverseLerp(5f, 50f, initOpinion);
            return crushFactor * RomanceSelectionChance * opinionMult;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            //Chose either sweet or sexy
            //Sweet: consider modesty, seriousness, loyal
            //Sexy: consider uninhibited, playful, passionate, sexdrive
            //Sexy should also consider how mtblovin calculates tick (younger, sexually active pawns will more likely to chose sexy)

            //Check the response.
            //Init success consider: tact,
            //reci success consider: RomanceAttempt SuccessChance
            //based on approach consider:
            //Sweet: use random topic alignment to do a bit of personality screening.
            //Sexy: recipient uninhibited, playful, passionate, sexdrive check


            //If successful, give opinion and mood thought

            //Depending on how successful it is, it may trigger hangout or hookup

            //If unsuccessful, give opinion and mood thought
            //On hard shutdown, give rebuff thought, which should shutdown any more attempts at flirting too.
            return;
        }
    }
}
