using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Noise;

namespace Maux36.RimPsyche.Relationship
{
    //Interaction only for x, SH, LB, D as LF+ gets flagged by LovePartnerRelationExists check in RandomSelectionWeight.
    //LF+ shuld get their own version of Flirt(SweetTalk) with different set of requirements and chances.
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
            //Q: Is this really the right way to go about this? Maybe patch RelationsTrackerTickInterval instead

            float RomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (RomanceSelectionChance == 0f) return 0f;
            var initFlirtSelectionChance = RelationUtility.AdjustSelectionWeightMaxOpinion(50f, RomanceSelectionChance, initiator.relations.OpinionOf(recipient));

            //Relationship based chance factor
            float relationMult = 1f;
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy)
                    relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart)
                    relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date)
                    relationMult = 1.2f;
            }

            //Crush based chance factor
            float crushFactor = 1f;
            int crushId = RelationUtility.GetCrushPawnIdNumber(initiator);
            if (crushId != -1)
            {
                if (crushId == recipient.thingIDNumber) crushFactor = 1.3f; //More likely to flirt with the crush
                else crushFactor = 0.1f; //Less likely to flirt with someone other than the crush
            }

            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initPsyche.Sexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || 3.75~[5]~6.875 , 6~[8]~11 || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            //TODO: Sexdrive should be extracted to a public method so that it can be patched if RJW or Intimacy is loaded
            //TODO: Score calculation.
            float initSexdrive = RelationUtility.GetSexdrive(initiator);
            float initSexNeedFactor = RelationUtility.GetSexNeed(initiator);
            float baseScore = 5f;
            float steamyScore = baseScore * initSexdrive * initSexNeedFactor * steamyFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (need) 

            if (steamyScore <= sweetScore)
            {
                //Sweet
                //TODO: more sophiscated criteria
                if (convoCount < 4)
                    return 0f;
            }
            else
            {
                //ALL: pawn should be willing to attempt romance to other pawn, which passes automatically.
                if (GetNeedFactor(initiator) < 0.2f)
                    return 0f;
                //Vanilla criteria: minLovinTick
                //RJW/Intimacy crietria: willing to engage in their system.
                //TODO: Externalize this for RJW/Intimacy harmony patch
            }

            return initFlirtSelectionChance * relationMult * crushFactor;
        }



        //=======Note on Sweet/Steamy=======

        //[1] General Principle
        //Convo score 5 is the baseline, 8 is the standard, 10 is ideal.

        //[2] Sweet Inclined pawns with rejection
        //Combined factors can nudge sweet~steamy to become *0.51 ~ [1] ~ *1.917.
        //-> With 5 steamyScore, convoScore has to be > 2.55 ~ [5] ~ 9.583 to allow sweet.
        //!!ConvoScore smaller than 4 always fails sweet (Unless there is already a relationship between them).
        //--> Sweet inclined pawns may still attempt sweeet and get rejected.

        //[3] Steamy Inclined pawns will attempt steamy even when convo avg 8
        //With 0 relationship, the sweetScore standard 8 falls short in extremely steamy case.
        //This means even pawns with 8 sweetScore will still first aim to become lovebuddies instead of sweethearts if they are extremely steamy.

        //=================================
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

            //Sweet Chance
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initSexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Chance
            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            //TODO: Sexdrive should be extracted to a public method so that it can be patched if RJW or Intimacy is loaded
            float initSexdrive = 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb (* sexdrive)
            //Need should also affect this, so that desperate pawns prefer steamy
            float steamyScore = 5f * initSexdrive * steamyFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)

            //Success Chance (Uses recipient's factors)
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float flirtedScore = 0f; //0.1f * flirted opinion. Successful flirts helps via flirtScore.
            float sweetBase = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f))) * reciSweetFactor; //--> 5: 0.375~[0.5]~0.625 | 8: 0.6~[0.8]~1 
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = RelationUtility.AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));

            //Vanilla: Use baseRomSuccessChance / otherPawn's liberalFactor, sexDrive
            //RJW/Intimacy: use their own system value like need level, their own appraisal in place of "LovinTick etc"
            float steamyBase = 1f;
            float steamySuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, steamyBase);
            if (steamySuccessChance > 0f)
                steamySuccessChance = RelationUtility.AdjustSuccessChanceMaxOpinion(50f, steamySuccessChance, recipient.relations.OpinionOf(initiator));

            float flirtRand = Rand.Value;

            if (initSexuality.TryGetRomanticRelationDef(recipient, out PawnRelationDef relDef))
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
            if (steamyScore <= sweetScore)
            {
                if (flirtRand > sweetSuccessChance)
                {
                    //HardShutdown
                    // If this has gone on for multiple times, see if they should do hard shutdown
                    // {
                    //     // Give: "Shut me down" opinion (harsh for a few days, lower to -3~-5, last about a year). Prevents getting smitten opinion.
                    //     // Log accordingly (Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.)
                    //     return;
                    // }

                    //Gentle Let Down
                    var rebuffedDef = ThoughtDefOf.RebuffedMyRomanceAttempt;
                    var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(rebuffedDef.ThoughtClass);
                    letDownThought.def = rebuffedDef;
                    letDownThought.Init();
                    letDownThought.opinionOffset *= 0.5f;
                    letDownThought.moodOffset = (int)(letDownThought.moodOffset * 0.5f);
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, recipient);
                    //Log accordingly (Init tried to make a move, reci didn't respond well)
                    return;
                }
                else
                {
                    var flirtedDef = DefOfRPR.RPR_FlirtedWith;
                    Thought_MemorySocial flirtedThought = null;
                    if (flirtRand < 0.5f * sweetSuccessChance)
                    {
                        if (false) //Can do hangout job now
                        {
                            //Ask to hang out
                            //Log accordingly
                            //extra sentence: they decided to spend some extra time together
                        }
                        else
                        {
                            //Give raincheck. Rainchecked pawn's next interaction chance gets adjusted to favor this interaction if Can do hangout job now, and interacted calculation is skipped to the hangout.
                            flirtedThought = (Thought_MemorySocial)Activator.CreateInstance(flirtedDef.ThoughtClass);
                            flirtedThought.def = flirtedDef;
                            flirtedThought.Init();
                            initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(flirtedThought, recipient);
                            return;
                        }
                    }
                    //Flirted successfully
                    flirtedThought = (Thought_MemorySocial)Activator.CreateInstance(flirtedDef.ThoughtClass);
                    flirtedThought.def = flirtedDef;
                    flirtedThought.Init();
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(flirtedThought, recipient);
                    //Log accordingly
                    //Init made a move, reci responded positively
                    return;
                }
            }
            else
            {
                //Steamy
                //Vanilla criteria: pawn should be willing to attempt romance to other pawn
                //RJW/Intimacy crietria: willing to engage in their system.
                //RJW/Intimacy: also use LovinTick etc
                //TODO: Externalize this for RJW/Intimacy harmony patch
                float RecipientRandSelWeight = RelationUtility.RomanceWorker.RandomSelectionWeight(recipient, initiator) * GetNeedFactor(recipient);
                //base = GenerateRandomMinTicksToNextLovin || use (G-(LovinTick-Curtick))/G like a need level
                //Should also check for This pawn's own need level
                if (RecipientRandSelWeight <= 0f)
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
                else
                {
                    if (flirtRand > steamySuccessChance)
                    {
                        //HardShutdown
                        // If this has gone on for multiple times, see if they should do hard shutdown
                        // {
                        //     // Give: "Shut me down" mood (harsh for a few days, lower to -3~-5, last about a year). Prevents getting smitten mood.
                        //     // Log accordingly (Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.)
                        //     return;
                        // }

                        //Gentle Let Down
                        var rebuffedDef = ThoughtDefOf.RebuffedMyRomanceAttempt;
                        var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(rebuffedDef.ThoughtClass);
                        letDownThought.def = rebuffedDef;
                        letDownThought.Init();
                        letDownThought.opinionOffset *= 0.5f;
                        letDownThought.moodOffset = (int)(letDownThought.moodOffset * 0.5f);
                        initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, recipient);
                        //Log accordingly (Init tried to make a move, reci didn't respond well)
                    }
                    else
                    {
                        if (flirtRand < 0.5f * steamySuccessChance)
                        {
                            float reciNeedFactor = GetNeedFactor(initiator);
                            if (reciNeedFactor > 0.2f)
                            {
                                //Ask to hang out
                                //Log accordingly
                                //extra sentence: they decided to spend some extra time together
                            }
                            else
                            {
                                //Give greater success
                            }
                        }
                        //Flirted successfully
                        var flirtedDef = DefOfRPR.RPR_FlirtedWith;
                        var flirtedThought = (Thought_MemorySocial)Activator.CreateInstance(flirtedDef.ThoughtClass);
                        flirtedThought.def = flirtedDef;
                        flirtedThought.Init();
                        initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(flirtedThought, recipient);
                        //Log accordingly
                        //Init made a move, reci responded positively
                    }
                }


                //if baseRomSuccessChance > RimPsycheSexualitySettings.minRelAttraction;
                //should use opinionFactor so that opinion higher than 45 can boost SRC lower than minRelAttraction.
                //If Steamy success chance above success threshold -> Ask to make out/hookup
                //Young pawns can only engage in make-out, not hook-up|quickLove.
                //(use LovinAgeFactor to determine if they can do anything more than makeout)
                //If in-beetween: get flirted successful mood
                return;
            }
        }
        public static float GetNeedFactor(Pawn pawn)
        {
            //MilestoeHourTick: infinite at age 0, 12H at prime, 60H at old age
            float milestoneHourTick = 12f * LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn) * 2500f;
            float tickDiff = Find.TickManager.TicksGame - pawn.mindState.canLovinTick;
            if(tickDiff <= 0f)
            {
                return 0f;
            }
            else
            {
                return Mathf.Min(1f, 0.5f * tickDiff/milestoneHourTick);
                // milestoneHourTick past canLovinTick --> 0.5
                // two milestoneHourtick past canLovinTick --> 1
                // This means prime age pawn takes 1 day to deplete the need completely.

            }
        }
    }
}
