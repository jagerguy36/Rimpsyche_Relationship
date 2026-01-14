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
            //Q: Is this really the right way to go about this? Maybe implement compTick to check designated tick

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
            //TODO: decide if opinion factor should just return 1f;
            //If Sexuality Module is loaded, get preference and multiply, as RPS only patches SRC if RPR is not loaded.
            float preference = 1f;
            baseRomSuccessChance *= preference;
            
            //Sweet Chance
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initSexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.625)
            //Score 8 is the standard point of calculation, as a relationship where convos give 8 will easily keep the relationship high enough.
            //With optimal Factors, 4.923076 can act as 8
            //With worst case Factors, 10.667 can act as 8
            
            //Steamy Chance
            float liberalFactor = initPsyche.Evaluate(RelationshipFormula.RPR_LiberalFactor); //0.75~1.25
            float forwardnessFactor = initPsyche.Evaluate(RelationshipFormula.RPR_ForwardnessFactor); //0.85~1.15
            float initSexdrive = 5f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb * 5f (* sexdrive if sexuality loaded) | 5f * sexdrive ranges 0~7.5 | Hyper sexdrive will be equivalent to having average of 7.5 conversation.
            float steamyScore = initSexdrive * liberalFactor * forwardnessFactor;
            //Steamy score is basically 5 * (sexdrive) * (0.6375 ~ 1.4375)
            //With Sexuality loaded, 5 * sexdrive can range from 0~7.5
            //This means, with personality factor at 1, the steamy score of average pawn will be 5, and hypersexual pawn will be 7.5

            //With personality factors at 1, a pawn with average sexdrive will attempt sweet if their convoScore is higher than 5
            //This means we are considering convoScore 5 as the starting point where average pawns will attempt to be sweet

            //Psyche factors of both scores combined can modify the relationship of sweet~steamy to become *0.51 ~ *1.917.
            //This means at the average 5f steamyScore, convoScore has to be 2.55 ~ [5] ~ 9.583 to be bigger.
            //This is problematic because convoScore smaller than 4 has no chance of ever succeeding sweet interaction unless there is already a relationship between them.
            //This means pawns with predisposition towards sweet interaction will stil attempt sweet interaction and get rejected.
            //The rejected mood debuff will deter a little bit, but still the randomSelectionChance can be high.

            //With 0 relationship, the sweetScore standard 8 falls short in extremely steamy case.
            //This means even pawns with 8 sweetScore will still first aim to become lovebuddies instead of sweethearts if they are extremely steamy.

            //Success Chance
            
            //Success chance uses recipient's sweet related psyche while selection chance uses initiator's sweet related psyche.
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float flirtedScore = 0f; //0.1f * flirted opinion
            float sweetBase = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f))) * reciSweetFactor;
            //--> based on reciSweetFactor, convoScore < [4] gives 0f base
            //======This means maybe convoScore < 4 should be routed to Steamy?
            //======And if the pawn can't even meet the steamy chance, they should not have tried romance in the first place..?
            //======With sexuality module, the rebuffed thought will block further interaction, but without it, constant negative mood granted.
            //
            //======This is similar to the vanilla problem of 
            //--> based on reciSweetFactor, at convoScore 5: 0.375~[0.5]~0.625 base
            //--> based on reciSweetFactor, at convoScore 8: 0.6~[0.8]~1 base
            //--> based on reciSweetFactor, convoScore > x~[x]~8.5 gives 1f base
            float sweetBaseChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase); //becomes 1 if psychic bond is formed. Otherwise, normal calculation using Clamp(base * SRC * Part * Opin)
            //Consider: more tactful pawns consider the recipient's base chance on selecting their approach??
            float initRandRange = 0.1f + 0.05f * initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Spontaneity);
            float sweetRand = Rand.Range(-initRandRange, initRandRange) + sweetBaseChance;
            //Todo: spontaneity affect random range

            if (initSexuality.TryGetRomanticRelationDef(recipient, out relDef))
            {
                if (relDef == DefOfRPR.RPR_Lovebuddy)
                {
                    //See if the lovebuddy also wants to become sweet.
                    //Check if sweetScore is above a certain threshold? or Check if it's above Steamy
                    //--> If above threshold: if both sweet steamy are above threshold, they will go for steamy once then sweet always after.
                    //--> If above steamy: Some pawns will never go sweet unless something changes.
                    //Maybe : check if above threshold to see if they will ever do sweet.
                    //Then see if they want to go steamy based on needs/mtb/

                    //Case wants sweet
                        // 0 [Fail] 0.5 [Success] 0.625 [Brilliant] 1
                        //If RandomCompat < 0.5 -> Gentle let down. (Will prevent romance for some time)
                        //If RandomCompat > 0.625 -> Ask to hang out
                        //If in-between: -> flirted
                        //If in-between: -> makeout
                    //else
                        //Flirted or make out
                        //For (relDef == DefOfRPR.RPR_Lovebuddy) success chance is much higher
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
                if (sweetRand < 0.5f) //probability 50/50 at exactly 5 convo/flirt Score
                {
                    //See if this pawn is attempting a hopeless romance.
                    //If it is hopeless and they have been let down multiple times, commence hard shutdown.
                    //Hard shutdown will remove crush thought and replace it with Shut me down.
                    //This is to prevent pawn endlessly attempting hopeless romance because of smitten opinion.
                    //Shut me down mood should prevent getting smitten mood
                    //Shut me down mood should be harsh for a few days, and then should lower.
                    //Shut me down opinion should be harsh for a few days, and should alst about a year or half with -3~-5 opinion.
                    //Log accordingly
                    //Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.


                    //Gentle Let Down
                    var rebuffedDef = ThoughtDefOf.RebuffedMyRomanceAttempt;
                    var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(rebuffedDef.ThoughtClass);
		            letDownThought.def = rebuffedDef;
		            letDownThought.Init();
                    letDownThought.opinionOffset *= 0.5f;
                    letDownThought.moodOffset = (int)(letDownThought.moodOffset * 0.5f);
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, recipient);
                    //Log accordingly
                    //Init tried to make a move, reci didn't respond well
                    return;
                }
                if (sweetRand > 0.8f) //probability 50/50 at exactly 8 convo/flirt Score
                {
                    //Ask to hang out
                    //Log accordingly
                    //Init asked to hang out, reci agreed to spend time.
                }
                else
                {
                    //Flirted successfully
                    var flirtedDef = DefOfRPR.RPR_FlirtedWith;
                    var flirtedThought = (Thought_MemorySocial)Activator.CreateInstance(flirtedDef.ThoughtClass);
		            flirtedThought.def = flirtedDef;
		            flirtedThought.Init();
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(flirtedThought, recipient);
                    //Log accordingly
                    //Init made a move, reci responded positively
                }
                return;
            }
            else
            {
                //Steamy
                //Vanilla criteria: pawn should be willing to attempt romance to other pawn
                //RJW/Intimacy crietria: willing to engage in their system.
                //TODO: Externalize this for RJW/Intimacy harmony patch
                float RecipientRandSelWeight = RelationUtility.RomanceWorker.RandomSelectionWeight(recipient, initiator);
                //RJW/Intimacy: also use LovinTick etc
                //base = GenerateRandomMinTicksToNextLovin || use (G-(LovinTick-Curtick))/G like a need level
                //Should also check for This pawn's own need level
                if (RecipientRandSelWeight<=0f)
                {
                    //If this has gone on for multiple times, see if they should do hard shutdown
                    //Log accordingly
                    //Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.

                    //Rebuff (Vanilla Style)
                    var rebuffedDef = ThoughtDefOf.RebuffedMyRomanceAttempt;
                    var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(rebuffedDef.ThoughtClass);
		            letDownThought.def = rebuffedDef;
		            letDownThought.Init();
                    //Log accordingly
                    //Init tried to make a move, reci did not respond.
                    return;
                }
                //Hooking up is compatible. Decide whether to gentle letdown / flirt / makeout
                //Vanilla: Use baseRomSuccessChance / otherPawn's liberalFactor, sexDrive
                //RJW/Intimacy: use their own system value like need level, their own appraisal in place of "LovinTick etc"


                //if baseRomSuccessChance > RimPsycheSexualitySettings.minRelAttraction;
                //should use opinionFactor so that opinion higher than 45 can boost SRC lower than minRelAttraction.
                //If Steamy success chance above success threshold -> Ask to make out/hookup
                //Young pawns can only engage in make-out, not hook-up|quickLove.
                //(use LovinAgeFactor to determine if they can do anything more than makeout)
                //If in-beetween: get flirted successful mood
                return;
            }

            return;
        }
    }
}
