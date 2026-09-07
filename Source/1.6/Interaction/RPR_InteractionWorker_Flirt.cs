using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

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

            //Q: Is this really the right way to go about this? Maybe patch RelationsTrackerTickInterval instead
            RelationUtility.CleanUpRelationships(initiator);
            RelationUtility.CleanUpRelationships(recipient);

            //Base flirt chance
            float RomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (RomanceSelectionChance == 0f) return 0f; //Needs to be abe to do vanilla romance to flirt at least.
            var initFlirtSelectionChance = RelationUtility.AdjustSelectionWeightMaxOpinion(50f, RomanceSelectionChance, initiator.relations.OpinionOf(recipient));

            //Relationship based chance factor
            float relationMult = 1f;
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.2f;
            }

            //Crush based chance factor
            float crushFactor = 1f;
            int crushId = RelationUtility.GetCrushPawnIdNumber(initiator);
            if (crushId != -1)
            {
                if (crushId == recipient.thingIDNumber) crushFactor = 1.3f; //More likely to flirt with the crush
                else crushFactor = 0.1f; //Less likely to flirt with someone other than the crush
            }

            // //Romance Scores
            // (float sweetScore, float steamyScore, _, _) = RelationUtility.GetRomanceScores(initiator, initPsyche, recipient, reciPsyche, out int convoCount);

            // if (steamyScore <= sweetScore)
            // {
            //     //Sweet
            //     //TODO: more sophiscated criteria.
            //     //Or just run conversation instead in this case.
            //     if (convoCount < 4)
            //         return 0f;
            // }
            // else
            // {
            //     //ALL: pawn should be willing to attempt romance to other pawn, which passes automatically.
            //     if (GetNeedFactor(initiator) < 0.2f)
            //         return 0f;
            //     //Vanilla criteria: minLovinTick
            //     //RJW/Intimacy crietria: willing to engage in their system.
            //     //TODO: Externalize this for RJW/Intimacy harmony patch.
            //     //Maybe let them run the steamy flirt itself for opinion, just gate hookup?
            // }
            // Log.Message($"{initiator.LabelShort}->{recipient.LabelShort} | sweet:{sweetScore}, steamy: {steamyScore} | initFlirtSelectionChance: {initFlirtSelectionChance} | SelectionChance: {initFlirtSelectionChance * relationMult * crushFactor}");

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
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return;
            PlayLogEntry_Interaction entry;

            (float sweetScore, float steamyScore, float sweetSuccessChance, float steamySuccessChance) = RelationUtility.GetRomanceScores(initiator, initPsyche, recipient, reciPsyche, out int convoCount);

            float flirtRand = Rand.Value;

            //if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out PawnRelationDef relDef))
            //{
            //    if (relDef == DefOfRPR.RPR_Lovebuddy)
            //    {
            //        //See if the lovebuddy also wants to become sweet.
            //        //Check if sweetScore is above a certain threshold? or Check if it's above Steamy
            //        //--> If above threshold: if both sweet steamy are above threshold, they will go for steamy once then sweet always after.
            //        //--> If above steamy: Some pawns will never go sweet unless something changes.
            //        //Maybe : check if above threshold to see if they will ever do sweet.
            //        //Then see if they want to go steamy based on needs/mtb/

            //        //Case wants sweet
            //        // 0 [Fail] 0.5 [Success] 0.625 [Brilliant] 1
            //        //If RandomCompat < 0.5 -> Gentle let down. (Will prevent romance for some time)
            //        //If RandomCompat > 0.625 -> Ask to hang out
            //        //If in-between: -> flirted
            //        //If in-between: -> makeout
            //        //else
            //        //Flirted or make out
            //        //For (relDef == DefOfRPR.RPR_Lovebuddy) success chance is much higher
            //    }
            //    else //Sweetheart or Date
            //    {
            //        //SweetHeart
            //        //Get Sweet Interaction Success Chance.
            //        //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
            //        //If fail -> Only get flirted successful mood
            //        //If success -> Ask to hang out (has a chance to ask out and become Date at the end)

            //        //Date
            //        //Get Max of Sweet and Steamy Success chance
            //        //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
            //        //If fail -> Only get flirted successful mood
            //        //If success -> Go on a date (hangout->hookup)
            //        return;
            //    }
            //}
            Log.Message($"{initiator.LabelShort} -> {recipient.LabelShort} Flirting. IsSweet: {steamyScore <= sweetScore}");

            //Case No relationship or LoveBuddy
            if (steamyScore <= sweetScore)
            {
                if (convoCount < 4)
                {
                    Log.Message("They are not familiar enough to do sweet-flirt. Do conversation instead.")
                    DefOfRimpsyche.Rimpsyche_StartConversation.Worker.Interacted(initiator recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets)
                    return;
                }
                if (flirtRand > sweetSuccessChance) //Fail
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
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Flirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    Log.Message("Sweet Fail case");
                    return;
                }
                else //Success
                {
                    var flirtedThoughtDef = DefOfRPR.RPR_FlirtedWith;
                    Thought_MemorySocial flirtedThought = null;
                    if (flirtRand < 0.5f * sweetSuccessChance && RelationUtility.CanEverDoActivities(initiator, recipient))
                    {
                        if (RelationUtility.CanDoActivitiesNow(initiator, recipient) && RelationUtility.TryExecuteHangout(initiator, recipient, true)) //Can do hangout job now
                        {
                            Log.Message("hangout started");
                            //Log accordingly
                            //extra sentence: they decided to spend some extra time together
                        }
                        else
                        {
                            Log.Message("give raincheck hangout");
                            //If this raincheck happened because there was no table, give message too.
                            //Give raincheck. Rainchecked pawn's next interaction chance gets adjusted to favor this interaction if Can do hangout job now, and interacted calculation is skipped to the hangout.
                        }
                    }
                    //Flirted successfully
                    flirtedThought = (Thought_MemorySocial)Activator.CreateInstance(flirtedThoughtDef.ThoughtClass);
                    flirtedThought.def = flirtedThoughtDef;
                    flirtedThought.Init();
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(flirtedThought, recipient);
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Flirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    Log.Message("Sweet Success case");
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
                bool recipientWillingForSteamy = RelationUtility.RomanceWorker.RandomSelectionWeight(recipient, initiator) * GetNeedFactor(recipient) > 0f;
                //base = GenerateRandomMinTicksToNextLovin || use (G-(LovinTick-Curtick))/G like a need level
                //Should also check for This pawn's own need level
                if (!recipientWillingForSteamy)
                {
                    //HardShutdown
                    // If this has gone on for multiple times, see if they should do hard shutdown
                    // {
                    //     // Give: "Shut me down" mood (harsh for a few days, lower to -3~-5, last about a year). Prevents getting smitten mood.
                    //     // Log accordingly (Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.)
                    //     return;
                    // }

                    //Rebuff (Vanilla Style)
                    var rebuffedDef = ThoughtDefOf.RebuffedMyRomanceAttempt;
                    var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(rebuffedDef.ThoughtClass);
                    letDownThought.def = rebuffedDef;
                    letDownThought.Init();
                    initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, recipient);
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Flirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    Log.Message("Steamy Fail case 1");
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
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                        entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Flirt, initiator, recipient, extraSentencePacks);
                        Find.PlayLog.Add(entry);
                        Log.Message("Steamy Fail case 2");
                        return;
                    }
                    else
                    {
                        if (flirtRand < 0.5f * steamySuccessChance)
                        {
                            float initNeedFactor = GetNeedFactor(initiator);
                            float reciNeedFactor = GetNeedFactor(recipient);
                            if (initNeedFactor > 0.2f && reciNeedFactor > 0.2f && RelationUtility.CanEverDoActivitiesNow(initiator, recipient) && RelationUtility.TryExecuteMakeout(initiator, recipient))
                            {
                                Log.Message("makeout started");
                                //Log accordingly
                                //extra sentence: they decided to spend some extra time together
                            }
                            else
                            {
                                Log.Message("give raincheck hookup");
                            }
                        }
                        //Flirted successfully
                        var flirtedDef = DefOfRPR.RPR_FlirtedWith;
                        var flirtedThought = (Thought_MemorySocial)Activator.CreateInstance(flirtedDef.ThoughtClass);
                        flirtedThought.def = flirtedDef;
                        flirtedThought.Init();
                        initiator.needs?.mood?.thoughts?.memories?.TryGainMemory(flirtedThought, recipient);
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                        entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Flirt, initiator, recipient, extraSentencePacks);
                        Find.PlayLog.Add(entry);
                        Log.Message("Steamy Success case");
                        return;
                    }
                }


                //if baseRomSuccessChance > RimPsycheSexualitySettings.minRelAttraction;
                //should use opinionFactor so that opinion higher than 45 can boost SRC lower than minRelAttraction.
                //If Steamy success chance above success threshold -> Ask to make out/hookup
                //Young pawns can only engage in make-out, not hook-up|quickLove.
                //(use LovinAgeFactor to determine if they can do anything more than makeout)
                //If in-beetween: get flirted successful mood
            }
        }
        public static float GetNeedFactor(Pawn pawn)
        {
            //MilestoeHourTick: infinite at age 0, 12H at prime, 60H at old age
            float milestoneHourTick = 12f * LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn) * 2500f;
            float tickDiff = Find.TickManager.TicksGame - pawn.mindState.canLovinTick;
            if(tickDiff <= 0f)
            {
                Log.Message($"GetNeedFactor called for Pawn {pawn.LabelShort}: 0");
                return 0f;
            }
            else
            {
                Log.Message($"GetNeedFactor called for Pawn {pawn.LabelShort}: {Mathf.Min(1f, 0.5f * tickDiff / milestoneHourTick)}");
                return Mathf.Min(1f, 0.5f * tickDiff/milestoneHourTick);
                // milestoneHourTick past canLovinTick --> 0.5
                // two milestoneHourtick past canLovinTick --> 1
                // This means prime age pawn takes 1 day to deplete the need completely.

            }
        }
    }
}
