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
            //x: 1, LB: 1.1, SH: 1.3, D: 1.5
            float relationMult = 1f;
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef))
            {
                switch(relationDef)
                {
                    case DefOfRPR.RPR_Lovebuddy:
                        relationMult = 1.1f;
                        break;
                    case DefOfRPR.RPR_Sweetheart:
                        relationMult = 1.3f;
                        break;
                    case DefOfRPR.RPR_Date:
                        relationMult = 1.5f;
                        break;
                    default:
                        break;
                }
            }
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
            return RomanceSelectionChance * relationMult * crushFactor;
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
            float baseRomSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, 1f); //SRC * OpinionFactor * PartnerFactor
            float initPlayfulness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1

            //Sweet Chance
            float initLoyalty = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty); //-1~1
            float initAuthenticity = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Authenticity); //-1~1
            float sweetPersonalityFactor = 1f + initLoyalty * 0.15f + initAuthenticity * 0.05f - 0.05f * initPlayfulness; //0.75~1.25
            float relationship = Mathf.Min(1.3f, 1f + 3f * initSexuality.GetRelationshipWith(recipient)); //1~1.3
            //Cap relationship effect at 2
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient);
            float sweetScore = convoScore * sweetPersonalityFactor * relationship; //Score * (0.75~1.625)
            //When Score is 8, based on the Factors: 6~13
            //With optimal Factors, 4.923076 can act as 8
            //With worst case Factors, 10.6666 can act as 8
            
            //Steamy Chance
            float initPropriety = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
            float initAggressiveness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness); // -1~1
            float initConfidence = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1
            float liberalFactor = 1f - 0.2f * initPropriety + 0.05f * initPlayfulness; //0.75~1.25
            float forwardnessFactor = 1f + 0.05f * initAggressiveness + 0.1f * initConfidence; //0.85~1.15
            float initSexdrive = 5f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb * 5f (* sexdrive if sexuality loaded) | 5f * sexdrive ranges 0~7.5 | Hyper sexdrive will be equivalent to having average of 7.5 conversation.
            float steamyScore = initSexdrive * liberalFactor * forwardnessFactor;

            //Psyche factors can modify the relationship of drive/score to become *0.51 ~ *1.917.
            //This means at SD_1 convo score has to be 2.55 ~ [5] ~ 9.583 to be bigger than SD based on the psyche factors
            //Higher relationship will push the sweet score higher. The cap (2) will be big enough to nullify all psyche factors

            //Success Chance
            float sweetBase = 0.4f;
            //base: 0.4f, convoScore, relationship, initPsyche, ReciPsyche
            //If sweeet score cannot even reach where conversation gives at least 4 on average, don't try sweet.
            //--> if convoScore < 4f then base should become 0f.
            //--> if convoScore > 8f then base should become > 0.8f~0.9f.
            //--> if convoScore > 10f then base should become > 1f.
            //baseRomSuccessChance: base * ((Ori * Age * Beauty) * Bond * Gene * Rel) * Part * Opin
            //sweetRand = 0.4f * Rand.Value + RsChance
            float sweetRand = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            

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
                //Sweet
                //Get Sweet Score
                if (relDef == DefOfRPR.RPR_Lovebuddy)
                {
                    //Case lovebuddy
                    // 0 [Fail] 0.5 [Success] 0.625 [Brilliant] 1
                    //(Lovebuddy can enter here if their relationship pushes sweetScore above the steamyScore)
                    //If RandomCompat < 0.5 -> Gentle let down. (Will prevent romance for some time)
                    //If RandomCompat > 0.625 -> Ask to hang out
                    //If in-between: -> flirted
                    //If in-between: -> makeout
                }
                if (sweetRand < 0.5f)
                {
                    //Gentle Let Down
                    var rebuffedDef = ThoughtDefOf.RebuffedMyRomanceAttempt;
                    var letDownThought = (Thought)Activator.CreateInstance(rebuffedDef.ThoughtClass);
		            letDownThought.def = def;
		            letDownThought.Init();
                    letDownThought.opinionOffset *= 0.5f 
                    letDownThought.moodOffset *= 0.5f
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, otherPawn);
                }
                if (sweetRand > 0.8f)
                {
                    //Ask to hang out
                }
                else
                {
                    //Flirted successfully
                }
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
