using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Noise;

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
            
            //Relationship based chance factor
            float relationMult = 1f;
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy)
                    relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart)
                    relationMult = 1.3f;
                else if (relationDef == DefOfRPR.RPR_Date)
                    relationMult = 1.5f;
            }

            //Crush based chance factor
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
            float baseRomSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, 1f); //SRC * OpinionFactor(5~45) * PartnerFactor
            float initPlayfulness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1

            //TODO: Formularize factor when the values are settled

            //Sweet Chance
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initSexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.625)
            //Score 8 is the standard point of calculation, as a relationship where convos give 8 will easily keep the relationship high enough.
            //With optimal Factors, 4.923076 can act as 8
            //With worst case Factors, 10.667 can act as 8
            
            //Steamy Chance
            float initPropriety = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
            float initAggressiveness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness); // -1~1
            float initConfidence = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1
            float liberalFactor = 1f - 0.2f * initPropriety + 0.05f * initPlayfulness; //0.75~1.25
            float forwardnessFactor = 1f + 0.05f * initAggressiveness + 0.1f * initConfidence; //0.85~1.15
            float initSexdrive = 5f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb * 5f (* sexdrive if sexuality loaded) | 5f * sexdrive ranges 0~7.5 | Hyper sexdrive will be equivalent to having average of 7.5 conversation.
            float steamyScore = initSexdrive * liberalFactor * forwardnessFactor;
            //Steamy score is basically 5 * (sexdrive) * (0.6375 ~ 1.4375)
            //With Sexuality loaded, 5 * sexdrive can range from 0~7.5
            //This means, with personality factor at 1, the steamy score of average pawn will be 5, and hypersexual pawn will be 7.5

            //With personality factors at 1, a pawn with average sexdrive will attempt sweet if their convoScore is higher than 5
            //This means we are considering convoScore 5 as the starting point where average pawns will attempt to be sweet

            //Psyche factors of both scores combined can modify the relationship of sweet~steamy to become *0.51 ~ *1.917.
            //This means at the average 5f steamyScore, sweetScore has to be 2.55 ~ [5] ~ 9.583 to be bigger.

            //With 0 relationship, the sweetScore standard 8 falls short in extremely steamy case.
            //This means even pawns with 8 sweetScore will still first aim to become lovebuddies instead of sweethearts if they are extremely steamy.

            //Success Chance
            
            //Selection chance uses initiator's sweet related psyche.
            //Success chance uses recipient's sweet related psyche.
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.sweetFactor); //0.75~1.25
            float sweetX = Mathf.Max(convoScore * reciSweetFactor, 4.5f);
            float sweetBase = (1f - (1f / (sweetX - 3.5f))) * 1.125f;
            //--> based on reciSweetFactor, convoScore < 3.6~[4.5]~6 gives 0f base
            //--> based on reciSweetFactor, at convoScore 5: 0.71591~[0.375]~0 base
            //--> based on reciSweetFactor, at convoScore 8: 0.95192~[0.875]~0.675 base
            //--> based on reciSweetFactor, convoScore > 10~[12.5]~16.6666 gives 1f base
            //---> The number itself is fine, but this means some pawns will only try to initiate sweet while they themselves are not willing to accept...?
            float sweetBaseChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase); //becomes 1 if psychic bond is formed. Otherwise, normal calculation using Clamp(base * SRC * Part * Opin)
            float sweetRand = 0.1f * Rand.Value + sweetBaseChance;
            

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
                    var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(rebuffedDef.ThoughtClass);
		            letDownThought.def = rebuffedDef;
		            letDownThought.Init();
                    letDownThought.opinionOffset *= 0.5f;
                    letDownThought.moodOffset = (int)(letDownThought.moodOffset * 0.5f);
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, recipient);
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
