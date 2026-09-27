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
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return;
            (float sweetScore, float steamyScore, float sweetSuccessChance, float steamySuccessChance) = RPR_FlirtUtility.GetRomanceScores(initiator, initPsyche, recipient, reciPsyche, out PawnRelationDef relationDef, out int convoCount);
            if (sweetSuccessChance > 0f && RPR_FlirtUtility.FulfilledRaincheck(initiator, initPsyche, recipient, reciPsyche))
                return;

            float rand = Rand.Value;
            InteractionDef sweetLog  = DefOfRPR.RPR_RomanticInteraction_SweetFlirt;
            InteractionDef steamyLog = DefOfRPR.RPR_RomanticInteraction_SteamyFlirt;
            RulePackDef good = DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            // --- Date: flirting is an invitation to spend time together ---
            if (relationDef == DefOfRPR.RPR_Date)
            {
                float chance = Mathf.Max(sweetSuccessChance, steamySuccessChance);

                //Sweet|Steamy: Extremely horny pawn should lead straight to makeout.
                RulePackDef sentence = (rand < chance)
                    ? RPR_FlirtUtility.TryHangoutOrRaincheck(initiator, initPsyche, recipient)
                    : good;

                RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, sentence,
                    steamyScore <= sweetScore ? sweetLog : steamyLog);
                return;
            }

            // --- Sweetheart: flirting is an invitation to spend time together ---
            if ( relationDef == DefOfRPR.RPR_Sweetheart)
            {
                //Sweet|Steamy: Sweetheart should be able to initiate steamy flirt too, with less severe penality.
                //If they do choose steamy and succeed
                RulePackDef sentence = (rand < sweetSuccessChance)
                    ? RPR_FlirtUtility.TryHangoutOrRaincheck(initiator, initPsyche, recipient)
                    : good;

                RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, sentence,
                    steamyScore <= sweetScore ? sweetLog : steamyLog);
                return;
            }

            // --- Love buddy: try steamy first, fall back to sweet ---
            bool loveBuddySweet = false;
            if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                float initNeed = RPR_FlirtUtility.GetMakeoutNeed(initiator);
                float adjustedSteamyScore = steamyScore * (0.5f + 0.5f * initNeed);

                if (adjustedSteamyScore > sweetScore)
                {
                    if (!RecipientWillingForSteamy(initiator, recipient, extraSentencePacks)) return;

                    // Softened failure band — they already know each other.
                    if (rand > 0.5f + 0.5f * steamySuccessChance)
                    {
                        RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, steamyLog);
                        return;
                    }

                    RulePackDef sentence = (rand <= steamySuccessChance)
                        ? RPR_FlirtUtility.TryMakeoutOrGood(initiator, recipient)
                        : good;

                    RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, sentence, steamyLog);
                    return;
                }
                loveBuddySweet = true;
            }

            // --- Sweet path: no relation yet, or a love buddy whose sweet side won ---
            if (loveBuddySweet || steamyScore <= sweetScore)
            {
                if (convoCount < 4)
                {
                    DefOfRimpsyche.Rimpsyche_StartConversation.Worker.Interacted(
                        initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets);
                    return;
                }

                if (rand > sweetSuccessChance)
                {
                    RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, sweetLog);
                    return;
                }

                RulePackDef sentence;
                if (rand >= 0.5f * sweetSuccessChance)
                {
                    sentence = good;
                }
                else if (loveBuddySweet)
                {
                    sentence = RPR_FlirtUtility.TryHangoutOrRaincheck(initiator, initPsyche, recipient);
                }
                else
                {
                    RPR_FlirtUtility.MakeSweetHearts(initiator, recipient);
                    sentence = DefOfRPR.Sentence_RimpsycheRelationshipFlirtedSweetheart;
                }

                RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, sentence, sweetLog);
                return;
            }

            // --- Steamy path: no relation yet ---
            if (!RecipientWillingForSteamy(initiator, recipient, extraSentencePacks)) return;

            if (rand > steamySuccessChance)
            {
                RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, steamyLog);
                return;
            }

            RulePackDef steamySentence = (rand < 0.5f * steamySuccessChance)
                ? RPR_FlirtUtility.TryMakeoutOrGood(initiator, recipient)
                : good;

            RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, steamySentence, steamyLog);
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
