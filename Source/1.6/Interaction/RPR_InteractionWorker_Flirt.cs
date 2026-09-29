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
            float baseRomanceSelectionChance = RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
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
            if (sweetSuccessChance > 0f && RPR_FlirtUtility.FulfilledRaincheck(initiator, initPsyche, recipient, reciPsyche, extraSentencePacks))
                return;

            //Decide Sweet vs Steamy
            bool isSweet = steamyScore < sweetScore;
            if (isSweet && convoCount < 4)
            {
                DefOfRimpsyche.Rimpsyche_StartConversation.Worker.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets);
                return;
            }
            float chance = isSweet ? sweetSuccessChance : steamySuccessChance;
            InteractionDef logDef = isSweet ? DefOfRPR.RPR_RomanticInteraction_SweetFlirt : DefOfRPR.RPR_RomanticInteraction_SteamyFlirt;

            float failLine = chance;
            float extremeLine = 0.5f * chance;
            bool established = false;
            int failureMode = 0; //0: Normal, 1: Gentle 2: Fizzle
            // An existing relationship softens failure and widens the extreme-success window.
            if (relationDef == DefOfRPR.RPR_Date)
            {
                failLine = 0.5f + 0.5f * chance;
                extremeLine = chance;
                failureMode = 2;
                established = true;
            }
            else if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                if (isSweet)
                {
                    failLine = 0.5f + 0.5f * chance;
                    extremeLine = chance;
                    failureMode = 2;
                }
                else
                {
                    failureMode = 1;
                }
                established = true;
            }
            else if (relationDef == DefOfRPR.RPR_Lovebuddy && !isSweet)
            {
                if (!isSweet)
                {
                    failLine = 0.5f + 0.5f * chance;
                    extremeLine = chance;
                    failureMode = 1;
                }
                established = true;
            }

            float rand = Rand.Value;

            //Failure Case
            if (rand > failLine || (!isSweet && !RPR_LovinUtility.RecipientWillingForSteamy(initiator, recipient)))
            {
                if (failureMode == 2) RPR_FlirtUtility.ResolveFizzle(initiator, recipient, extraSentencePacks, logDef);
                else if (failureMode == 1) RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, logDef, 0.5f);
                else RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, logDef);
                return;
            }

            //Extreme Success. Do Activities or Become sweethearts if sweet+notEstablished
            RulePackDef sentence = rand < extremeLine
                ? ExtremeSuccess(isSweet, established, initiator, initPsyche, recipient)
                : DefOfRPR.Sentence_RimpsycheRelationshipFlirtedGood;

            RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, sentence, logDef);
        }
        private static RulePackDef ExtremeSuccess(bool isSweet, bool established, Pawn init, CompPsyche initPsyche, Pawn reci)
        {
            if (!isSweet) return RPR_FlirtUtility.TryMakeoutOrGood(init, reci);
            if (!established)
            {
                RPR_FlirtUtility.MakeSweetHearts(init, reci);
                return DefOfRPR.Sentence_RimpsycheRelationshipFlirtedSweetheart;
            }
            return RPR_FlirtUtility.TryHangoutOrRaincheck(init, initPsyche, reci);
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
