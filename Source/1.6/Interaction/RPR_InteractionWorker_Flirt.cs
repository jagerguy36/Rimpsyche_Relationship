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
            // float initOpinion = initiator.relations.OpinionOf(recipient);
            // float opinionMult = Mathf.InverseLerp(5f, 75f, initOpinion);
            // Just use the original RomSelection's opinion mult without patching it out???
            // Or use relationship based lerp?? <- why not just use relationhip based multiplier?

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
            float baseRomSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient); //SRC * OpinionFactor * PartnerFactor
            float initPlayfulness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1

            //Sweet Chance
            float initLoyalty = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty); //-1~1
            float initAuthenticity = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Authenticity); //-1~1
            float sweetPersonalityFactor = 1f + initLoyalty * 0.2f + initAuthenticity * 0.1f - 0.05f * initPlayfulness; //0.65~1.35
            float relationship = 1f + initSexuality.GetRelationshipWith(recipient); //1~1.6 (Date ceiling is 0.6)
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient); //SD_0.5 4.55~2.50 | SD_1 9.09~5.00 | SD_1.5 13.64~7.50
            float sweetScore = convoScore * sweetPersonalityFactor;
            
            //Steamy Chance
            float initPropriety = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
            float initAggressiveness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness); // -1~1
            float initConfidence = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1
            float liberalFactor = 1f - 0.2f * initPropriety + 0.05f * initPlayfulness; //0.75~1.25
            float forwardnessFactor = 1f + 0.05f * initAggressiveness + 0.1f * initConfidence; //0.85~1.15
            float initSexdrive = 5f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb * 5f (* sexdrive if sexuality loaded) | 5f * sexdrive ranges 0~7.5 | Hyper sexdrive will be equivalent to having average of 7.5 conversation.
            float steamyScore = initSexdrive * liberalFactor * forwardnessFactor;

            if (initSexuality.TryGetRomanticRelationDef(recipient, out relDef))
            {
                if (relDef == DefOfRPR.RPR_Lovebuddy)
                {
                    //LoveBuddy logic is handled on the steamy interaction side so leave this empty
                }
                else //Sweetheart or Date
                {
                    //SweetHeart
                    //Get Sweet Interaction Success Chance.
                    //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                    //If fail -> Only get flirted successful mood
                    //If success -> Ask to hang out (has a chance to ask out and become Date at the end)

                    //Date
                    //Get Max of Sweet and Steamy Success chance
                    //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                    //If fail -> Only get flirted successful mood
                    //If success -> Go on a date (hangout->hookup)
                    return;
                }
            }
            //Case No relationship or LoveBuddy
            //Random Selection Chance has chosen that this pawn wants some kind of romantic interaction with the recipient.
            //Now we need to decide if they want to be sweet or steamy based on the score
            if (steamyScore <= sweetScore)
            {
                //Sweet Success Chance <- baseRomSuccessChance and RandomCompat (simulated convo of random 10 topics)
                //If sweeet score cannot even reach where conversation gives at least 4 on average, don't try sweet.
                //Sweet prospective: get random n simulated conversation result

                //Sweet
                //Get Sweet Score
                    //Case love body
                    // 0 [Fail] 0.25 [Success] 0.625 [Brilliant] 1
                    //(Love buddy can enter here if their relationship pushes sweetScore above the steamyScore)
                    //If RandomCompat < 0.25 -> Gentle let down. (Will prevent romance for some time)
                    //If RandomCompat > 0.625 -> Ask to hang out
                    //If in-between: -> flirted
                    //If in-between: -> makeout
                // 0 [Fail] 0.5 [Success] 0.8 [Brilliant] 1
                //If RandomCompat < 0.5 -> Gentle let down.
                //If RandomCompat > 0.8 -> Ask to hang out
                //If in-beetween: get flirted successful mood
            }
            else
            {
                //Steamy
                //Get Steamy success chance <-- Use baseRomSuccessChance and otherPawn's liberalFactor, sexDrive
                //If (relDef == DefOfRPR.RPR_Lovebuddy) then success chance becomes higher
                //If Steamy success chance below fail threshold -> Rebuff.
                //If Steamy success chance above success threshold -> Ask to make out
                //If in-beetween: get flirted successful mood
            }

            return;
        }
    }
}
