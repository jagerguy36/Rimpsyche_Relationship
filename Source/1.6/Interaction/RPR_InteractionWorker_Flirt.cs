using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    //Interaction only for x, SH, LB, D as LF+ gets flagged by LovePartnerRelationExists check in RandomSelectionWeight.
    //LF+ shuld get their own version of Flirt with different set of requirements and chances.
    public class RPR_InteractionWorker_Flirt : InteractionWorker
    {
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            //Check for relationship.
            //Clean up based on the criteria (SH 30 days Date 30 Days, LB last HU 30 days)
            //Criteria controllable in the setting

            float RomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (RomanceSelectionChance == 0f) return 0f;

            //Relationship based chance factor should go here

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
            //The default log will be suppressed with transpiler.
            //Should add appropriate interaction log based on the interaction type.
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var initPersonality = initPsyche.Personality;
            var initSexuality = initPsyche.Sexuality;
            var reciPsyche = recipient.compPsyche();
            var reciPersonality = reciPsyche.Personality;
            var reciSexuality = reciPsyche.Sexuality;
            PawnRelationDef relDef = null;
            //General success chance
            float initTact = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Tact);
            float baseRomSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient);
            float initPlayfulness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1

            //Sweet Chance
            float initLoyalty = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty); //-1~1
            float initAuthenticity = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Authenticity); //-1~1
            float sweetPersonalityFactor = 1f + initLoyalty * 0.2f + initAuthenticity * 0.1f - 0.05f * initPlayfulness; //0.65~1.35
            float relationship = 1f + 0.5f * initSexuality.GetRelationshipWith(recipient);
            //TODO: reconsider using randCompat as sweet score factor. This should maybe decide success chance rather than sweet score
            //Should use conversationAverage instead.
            //conversationAverage also takes into account how many conversation they have had. at 1: *0.65f at 10: *1.1f
            float randCompat = Rimpsyche_Utility.GetRandomCompatibility(initPsyche, reciPsyche); //0~2.75 || 1 when average is 8
            float sweetScore = randCompat * sweetPersonalityFactor;
            
            //Steamy Chance
            float initPropriety = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
            float initAggressiveness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness); // -1~1
            float initConfidence = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1
            float liberalFactor = 1f - 0.2f * initPropriety + 0.05f * initPlayfulness;
            float forwardnessFactor = 1f + 0.05f * initAggressiveness + 0.1f * initConfidence;
            float initSexdrive = initSexuality.GetAdjustedSexdrive() * 5f; //0~7.5 | Hyper sexdrive will be equivalent to having average of 7.5 conversation.
            float steamyScore = initSexdrive * liberalFactor * forwardnessFactor;

            if (initSexuality.TryGetRomanticRelationDef(recipient, out relDef))
            {
                if (relDef == DefOfRPR.RPR_Lovebuddy)
                {
                    //LoveBuddy logic is handled on the steamy interaction side so leave this empty
                }
                else //Sweetheart or Date+
                {
                    //SweetHeart
                    //Get Sweet Interaction Success Chance.
                    //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                    //If fail -> Only get flirted successful mood
                    //If success -> Ask to hang out (has a chance to ask out and become Date at the end)

                    //Date+
                    //Get Max of Sweet and Steamy Success chance
                    //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                    //If fail -> Only get flirted successful mood
                    //If success -> Go on a date (hangout->hookup)
                }
                return;
            }
            //Case No relationship or LoveBuddy
            //Random Selection Chance has chosen that this pawn wants some kind of romantic interaction with the recipient.
            //Now we need to decide if they want to be sweet or steamy
            //Sweet: consider loyal, authenticity(minor), also check for possible alignment, since Sweet will likely lead to More serious relationship.
            //Sweet should also consider relationship.
            //Steamy: consider uninhibited, playfulness(minor), sexdrive, aggressiveness, confidence
            //Steamy should also consider how mtblovin calculates tick (younger, sexually active pawns will more likely to choose steamy)
            if (steamyScore <= sweetScore)
            {
                //Sweet Success Chance
                //If sweeet score cannot even reach where conversation gives at least 4 on average, don't try sweet.(0.4f to be more generous)

                //Sweet
                //Get Sweet Score
                    //Case love body
                    //(Love buddy can enter here if their relationship pushse sweetScore above the steamyScore)
                //If Sweet score below catastrophic fail threshold -> Gentle let down. (Will prevent romance for some time)
                //If Sweet score below fail threshold -> flirted
                //If Sweet score above success threshold -> Ask to hang out
                //If in-between: -> makeout
                //If Sweet Score below fail threshold -> Gentle let down.
                //If Sweet Score above success threshold -> Ask to hang out
                //If in-beetween: get flirted successful mood
            }
            else
            {
                //Steamy
                //Get Steamy Score
                //If (relDef == DefOfRPR.RPR_Lovebuddy) then score becomes higher
                //If Steamy Score below fail threshold -> Rebuff.
                //If Steamy Score above success threshold -> Ask to make out
                //If in-beetween: get flirted successful mood
            }

            return;
        }
    }
}
