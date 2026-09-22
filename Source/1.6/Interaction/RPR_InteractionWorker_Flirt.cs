using RimWorld;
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
        private const int RecoveryTicks = 45000;   // 0.75 day
        private const float Floor = 0.05f;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            //Base flirt chance
            float baseRomanceSelectionChance = RPR_FlirtUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (baseRomanceSelectionChance == 0f) return 0f; //Needs to be abe to do vanilla romance to flirt at least.
            var initFlirtSelectionChance = RPR_FlirtUtility.AdjustSelectionWeightMaxOpinion(50f, baseRomanceSelectionChance, initiator.relations.OpinionOf(recipient));

            //RainCheck
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
            {
                Log.Message($"{initiator.LabelShort}<->{recipient.LabelShort} has raincheck");
                if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient))
                    return 20f;
            }

            //FlirtPacing
            float recencyFactor = Mathf.Lerp(Floor, 1f, initPsyche.Sexuality.TicksSinceLastFlirt / (float)RecoveryTicks);

            //Relationship based chance factor
            float relationMult = 1f;
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 1.05f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.1f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.2f;
            }
            relationMult *= RPR_FlirtUtility.DevelopingRelationshipPressureFactor(initiator, recipient);

            //Crush based chance factor
            float crushFactor = 1f;
            int crushId = RPR_FlirtUtility.GetCrushPawnIdNumber(initiator);
            if (crushId != -1)
            {
                if (crushId == recipient.thingIDNumber) crushFactor = 1.75f; //More likely to flirt with the crush
                else crushFactor = 0.1f; //Less likely to flirt with someone other than the crush
            }
            Log.Message($"{initiator.LabelShort}->{recipient.LabelShort} | initFlirtSelectionChance: {initFlirtSelectionChance} | recency: {recencyFactor} | relationMult: {relationMult} | crushFactor: {crushFactor} | SelectionChance: {initFlirtSelectionChance * recencyFactor * relationMult * crushFactor}");

            return initFlirtSelectionChance * recencyFactor * relationMult * crushFactor;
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
            (float sweetScore, float steamyScore, float sweetSuccessChance, float steamySuccessChance) = RPR_FlirtUtility.GetRomanceScores(initiator, initPsyche, recipient, reciPsyche, out PawnRelationDef relationDef, out int convoCount);
            float flirtRand = Rand.Value;
            Log.Message($"{initiator.LabelShort} -> {recipient.LabelShort} Flirting. steamyScore: {steamyScore}, sweetScore: {sweetScore} | IsSweet: {steamyScore <= sweetScore} | sweetSuccessChance: {sweetSuccessChance} , steamySuccessChance: {steamySuccessChance}");
            if (sweetSuccessChance > 0)
            {
                if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
                {
                    if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true))
                    {
                        Log.Message($"{initiator.LabelShort}<->{recipient.LabelShort} consume raincheck");
                        initPsyche.Sexuality.ConsumeRainCheck(recipient);
                        reciPsyche.Sexuality.ConsumeRainCheck(initiator);
                        return;
                    }
                    //Raincheck cannot be used now == just normal chance flirt. Continue as usual.
                }
                else
                {
                    Log.Message($"{initiator.LabelShort}<->{recipient.LabelShort} remove invalid raincheck");
                    //Remove invalidated checks if they exist
                    initPsyche.Sexuality.ConsumeRainCheck(recipient);
                    reciPsyche.Sexuality.ConsumeRainCheck(initiator);
                }
            }
            bool lovebuddySweat = false;
            if (relationDef == DefOfRPR.RPR_Date)
            {
                var dateSuccessChance = Mathf.Max(sweetSuccessChance, steamySuccessChance);
                if (flirtRand < dateSuccessChance && RPR_InteractionUtility.CanEverDoActivities(initiator, recipient)) //Success
                {
                    if (RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true)) //Can do hangout job now
                    {
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangout);
                    }
                    else
                    {
                        Log.Message($"{recipient.LabelShort} -> {initiator.LabelShort} gave raincheck");
                        initPsyche.Sexuality.GiveRainCheck(recipient);
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangoutLater);
                    }
                }
                else //Normal
                {
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                }
                RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                //TODO: utilize score
                if (steamyScore <= sweetScore)
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                else
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                Find.PlayLog.Add(entry);
                return;
            }
            else if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                if (flirtRand < sweetSuccessChance && RPR_InteractionUtility.CanEverDoActivities(initiator, recipient)) //Success
                {
                    if (RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true)) //Can do hangout job now
                    {
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangout);
                    }
                    else
                    {
                        Log.Message($"{recipient.LabelShort} -> {initiator.LabelShort} gave raincheck");
                        initPsyche.Sexuality.GiveRainCheck(recipient);
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangoutLater);
                    }
                }
                else //Normal
                {
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                }
                RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                //TODO: utilize score
                if (steamyScore <= sweetScore)
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                else
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                Find.PlayLog.Add(entry);
                return;
            }
            else if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                //TODO: implement more sofisticated adjusted steamy score
                float initNeed = RPR_FlirtUtility.GetMakeoutNeed(initiator);
                var adjustedSteamyScore = steamyScore * (0.5f + 0.5f * initNeed); //Penalize if need is satisfied. (Lovin on cooldown should treat is as full need.)
                if(adjustedSteamyScore > sweetScore) //Failed to do sweet with adjusted score. Do steamy.
                {
                    //Steamy
                    if (!RecipientWillingForSteamy(initiator, recipient, extraSentencePacks)) return;
                    else
                    {
                        var adjustedSteamySuccessChance = 0.5f + 0.5f * steamySuccessChance; //adjust the failure chance to half.
                        if (flirtRand <= steamySuccessChance) //If un-adjusted success chance passed: hook-up or good flirt
                        {
                            if (RPR_InteractionUtility.CanEverDoActivities(initiator, recipient))
                            {
                                float reciNeed = RPR_FlirtUtility.GetMakeoutNeed(recipient);
                                if (initNeed < 0.8f && reciNeed < 0.8f && RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteMakeout(initiator, recipient))
                                {
                                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHookup);
                                }
                                else
                                {
                                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                                }
                            }
                            else
                            {
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                            }
                            RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                            RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                            entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                            Find.PlayLog.Add(entry);
                            return;
                        }
                        else
                        {
                            if (flirtRand <= adjustedSteamySuccessChance)//If at least adjusted success chance passed: good flirt
                            {
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                                RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                                RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                                entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                                Find.PlayLog.Add(entry);
                                return;
                            }
                            else//could not even pass adjusted success chance: flirt bad
                            {
                                //HardShutdown??
                                //Gentle Let Down
                                RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 0.5f);
                                RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 0.5f);
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                                entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                                Find.PlayLog.Add(entry);
                                return;
                            }
                        }
                    }
                }
                //Try sweet flirt
                lovebuddySweat = true;
            }

            //Case No relationship
            if (lovebuddySweat || steamyScore <= sweetScore)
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
                    RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 0.5f);
                    RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 0.5f);
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    return;
                }
                else //Success
                {
                    if (flirtRand < 0.5f * sweetSuccessChance) //huge success && RPR_InteractionUtility.CanEverDoActivities(initiator, recipient)
                    {
                        if (lovebuddySweat)
                        {
                            if (RPR_InteractionUtility.CanEverDoActivities(initiator, recipient)) //Success
                            {
                                if (RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true)) //Can do hangout job now
                                {
                                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangout);
                                }
                                else
                                {
                                    Log.Message($"{recipient.LabelShort} -> {initiator.LabelShort} gave raincheck");
                                    initPsyche.Sexuality.GiveRainCheck(recipient);
                                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHangoutLater);
                                }
                            }
                            else //Normal
                            {
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                            }
                        }
                        else
                        {
                            RPR_FlirtUtility.MakeSweetHearts(initiator, recipient);
                            extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedSweetheart);
                        }
                    }
                    else
                    {
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                    }
                    //Flirted successfully
                    RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                    RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                    entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SweetFlirt, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(entry);
                    return;
                }
            }
            else
            {
                //Steamy
                if (!RecipientWillingForSteamy(initiator, recipient, extraSentencePacks)) return;
                else
                {
                    if (flirtRand > steamySuccessChance)
                    {
                        //HardShutdown??
                        //Gentle Let Down
                        RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 0.5f);
                        RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 0.5f);
                        extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                        entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                        Find.PlayLog.Add(entry);
                        return;
                    }
                    else //Flirted successfully
                    {
                        if (flirtRand < 0.5f * steamySuccessChance && RPR_InteractionUtility.CanEverDoActivities(initiator, recipient))
                        {
                            float initNeed = RPR_FlirtUtility.GetMakeoutNeed(initiator);
                            float reciNeed = RPR_FlirtUtility.GetMakeoutNeed(recipient);
                            if (initNeed < 0.8f && reciNeed < 0.8f && RPR_InteractionUtility.CanDoActivitiesNow(initiator, recipient) && RPR_InteractionUtility.TryExecuteMakeout(initiator, recipient))
                            {
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedHookup);
                            }
                            else
                            {
                                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                            }
                        }
                        else
                        {
                            extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood);
                        }
                        RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedWith_Initiator, 1f);
                        RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedWith_Recipient, 1f);
                        entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                        Find.PlayLog.Add(entry);
                        return;
                    }
                }
            }
        }
        public static bool RecipientWillingForSteamy(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks)
        {
            //TODO: Externalize this for RJW/Intimacy harmony patch
            //Vanilla criteria: pawn should be willing to attempt romance to other pawn
            //?? baseRomSuccessChance > RimPsycheSexualitySettings.minRelAttraction;
            //RJW/Intimacy crietria: willing to engage in their system w/o need consideration.
            bool recipientWillingForSteamy = RPR_FlirtUtility.RomanceWorker.RandomSelectionWeight(recipient, initiator) > 0f;
            if (!recipientWillingForSteamy)
            {
                //HardShutdown??
                //Rebuff (Vanilla Style)
                RPR_FlirtUtility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_FlirtedFailed_Initiator, 1f);
                RPR_FlirtUtility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_FlirtedFailed_Recipient, 1f);
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipFlirtedBad);
                var entry = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_SteamyFlirt, initiator, recipient, extraSentencePacks);
                Find.PlayLog.Add(entry);
                Log.Message("Steamy Fail case 1");
                return false;
            }
            return true;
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
