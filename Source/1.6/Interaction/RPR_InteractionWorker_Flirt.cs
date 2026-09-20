using RimWorld;
using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{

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

    //=============================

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

            //Base flirt chance
            float baseRomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (baseRomanceSelectionChance == 0f) return 0f; //Needs to be abe to do vanilla romance to flirt at least.
            var initFlirtSelectionChance = RelationUtility.AdjustSelectionWeightMaxOpinion(50f, baseRomanceSelectionChance, initiator.relations.OpinionOf(recipient));

            //RainCheck
            float raincheckOffset = 0f;
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
            {
                if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient))
                    raincheckOffset = 20f;
            }

            //Relationship based chance factor
            float relationMult = 1f;
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.2f;
            }
            relationMult *= RelationUtility.DevelopingRelationshipPressureFactor(initiator, recipient);

            //Crush based chance factor
            float crushFactor = 1f;
            int crushId = RelationUtility.GetCrushPawnIdNumber(initiator);
            if (crushId != -1)
            {
                if (crushId == recipient.thingIDNumber) crushFactor = 1.75f; //More likely to flirt with the crush
                else crushFactor = 0.1f; //Less likely to flirt with someone other than the crush
            }
            Log.Message($"{initiator.LabelShort}->{recipient.LabelShort} | initFlirtSelectionChance: {initFlirtSelectionChance} | SelectionChance: {initFlirtSelectionChance * relationMult * crushFactor}");

            return initFlirtSelectionChance * relationMult * crushFactor + raincheckOffset;
        }

        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            PlayLogEntry_Interaction entry;
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return;
            (float sweetScore, float steamyScore, float sweetSuccessChance, float steamySuccessChance) = RelationUtility.GetRomanceScores(initiator, initPsyche, recipient, reciPsyche, out PawnRelationDef relationDef, out int convoCount);
            float flirtRand = Rand.Value;
            Log.Message($"{initiator.LabelShort} -> {recipient.LabelShort} Flirting. IsSweet: {steamyScore <= sweetScore} | sweetSuccessChance: {sweetSuccessChance} , steamySuccessChance: {steamySuccessChance}");
            if (sweetSuccessChance > 0)
            {
                if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
                {
                    if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true))
                    {
                        Log.Message("consuming raincheck");
                        initPsyche.Sexuality.ConsumeRainCheck(recipient);
                        reciPsyche.Sexuality.ConsumeRainCheck(initiator);
                        return;
                    }
                    //Raincheck cannot be used now == just normal chance flirt. Continue as usual.
                }
                else
                {
                    //Remove invalidated checks if they exist
                    initPsyche.Sexuality.ConsumeRainCheck(recipient);
                    reciPsyche.Sexuality.ConsumeRainCheck(initiator);
                }
            }
            //Becoming date should be relatively easy.
            //Date is the "Trying to lock on to one possibility" period
            //1) Sweethearts sleep together -> become date.
            //2) hangout between sweethearts -> Successful: become date
            //3) hangout between lovebuddies -> Successful: become date
            if (relationDef == DefOfRPR.RPR_Date)
            {
                //Date
                //Get Max of Sweet and Steamy Success chance
                //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                //If fail -> Only get flirted successful mood
                //If success -> Go on a date (hangout->hookup)
                return;
            }
            if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                //SweetHeart
                //Get Sweet Interaction Success Chance.
                //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                //If fail -> Only get flirted successful mood
                //If success -> Ask to hang out (ask out and become Date at the end if good hangout)
                return;
            }
            if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                //compare Sweet<->Steamy, but with penalty to steamy if the need is already satisfied.
                //Also if they can't do lovin now due to cooldown
                //If the sweet > steamy * penalty or cooldown limit: then check the sweet success chance.
                //If not, then just check the steamy success.
                //Success and can makeout now, do makeout.
                //If not, then just steamy flirt.
                //There still is some fail chance (half) for lovebuddies even for steamy flirt
            }

            //Case No relationship or LoveBuddy
            if (steamyScore <= sweetScore)
            {
                Log.Message($"Chose sweet. flirtRand: {flirtRand}. sweetSuccessChance: {sweetSuccessChance}");
                if (convoCount < 4)
                {
                    DefOfRimpsyche.Rimpsyche_StartConversation.Worker.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets);
                    return;
                }
                if (flirtRand > sweetSuccessChance) //Fail
                {
                    //HardShutdown??
                    //Gentle Let Down
                    RelationUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 0.5f);
                    RelationUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 0.5f);
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    return;
                }
                else //Success
                {
                    if (flirtRand < 0.5f * sweetSuccessChance && RPR_InteractionUtility.CanEverDoActivities(initiator, recipient))
                    {
                        if (RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true)) //Can do hangout job now
                        {
                            extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangout);
                        }
                        else
                        {
                            initPsyche.Sexuality.GiveRainCheck(recipient);
                            extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangoutLater);
                        }
                    }
                    else
                    {
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                    }
                    //Flirted successfully
                    RelationUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                    RelationUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    return;
                }
            }
            else
            {
                //Steamy
                //TODO: Externalize this for RJW/Intimacy harmony patch
                //Vanilla criteria: pawn should be willing to attempt romance to other pawn
                //?? baseRomSuccessChance > RimPsycheSexualitySettings.minRelAttraction;
                //RJW/Intimacy crietria: willing to engage in their system w/o need consideration.
                bool recipientWillingForSteamy = RelationUtility.RomanceWorker.RandomSelectionWeight(recipient, initiator) > 0f;
                if (!recipientWillingForSteamy)
                {
                    //HardShutdown??
                    //Rebuff (Vanilla Style)
                    RelationUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 1f);
                    RelationUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 1f);
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    Log.Message("Steamy Fail case 1");
                    return;
                }
                else
                {
                    if (flirtRand > steamySuccessChance)
                    {
                        //HardShutdown??
                        //Gentle Let Down
                        RelationUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 0.5f);
                        RelationUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 0.5f);
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                        entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                        Find.PlayLog.Add(entry);
                        Log.Message("Steamy Fail case 2");
                        return;
                    }
                    else //Flirted successfully
                    {
                        if (flirtRand < 0.5f * steamySuccessChance && RPR_InteractionUtility.CanEverDoActivities(initiator, recipient))
                        {
                            float initNeedFactor = RelationUtility.GetNeedFactor(initiator);
                            float reciNeedFactor = RelationUtility.GetNeedFactor(recipient);
                            if (initNeedFactor > 0.2f && reciNeedFactor > 0.2f && RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteMakeout(initiator, recipient))
                            {
                                Log.Message("makeout started");
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHookup);
                            }
                            else
                            {
                                Log.Message("hookup doesn't have rainchecks");
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                            }
                        }
                        else
                        {
                            extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                        }
                        RelationUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                        RelationUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                        entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                        Find.PlayLog.Add(entry);
                        Log.Message("Steamy Success case");
                        return;
                    }
                }
            }
        }
    }
}
//Hard shutdown:
// If some attempt has gone on for multiple times and failed, see if they should do hard shutdown
// {
//     // Give: "Shut me down" opinion (harsh for a few days, lower to -3~-5, last about a year). Prevents getting smitten opinion.
//     // Log accordingly (Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.)
//     return;
// }
