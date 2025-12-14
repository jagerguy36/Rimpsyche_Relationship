using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_Flirt : InteractionWorker
    {
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            float RomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (RomanceSelectionChance == 0f) return 0f;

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
            float initOpinion = initiator.relations.OpinionOf(recipient);
            float opinionMult = Mathf.InverseLerp(5f, 50f, initOpinion);
            return crushFactor * RomanceSelectionChance * opinionMult;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            //If relationship-> flirt gives mood, and successful chance (lower for rel) goes either way to their respective interactions. (no fail)


            //General success chance
            //Init success consider: tact,
            //reci success consider: RomanceAttempt SuccessChance

            //Chose either sweet or steamy
            //Sweet: consider modesty, loyal, authenticity(minor), emotionality(minor)
            //Steamy: consider uninhibited, passionate, sexdrive, aggressiveness, confidence
            //Steamy should also consider how mtblovin calculates tick (younger, sexually active pawns will more likely to chose sexy)
            float sweetChance = 0.5f;
            float opinionToGive = 0f;
            float successScore;
            bool shouldHangout = false;
            bool shouldHookup = false;
            if (Rand.Value < sweetChance)
            {
                //Sweet: use random topic alignment to do a bit of personality screening.
                float sweetSuccessChance = 0.5f;
                float hangoutChance = 0.75f;

                successScore = 0.5f; // Use Topic/Flirt method to get score

                if (successScore < sweetSuccessChance)
                {
                    opinionToGive = 1f;
                    if (successScore < hangoutChance)
                    {
                        shouldHangout = true;
                    }
                }
                else
                {
                    opinionToGive = -1f;
                }
            }
            else
            {
                //Steamy: recipient uninhibited, playful, passionate, sexdrive check
                float steamySuccessChance = 0.5f;
                float hookupChance = 0.75f;

                successScore = 0.5f; // Use Topic/Flirt method to get score. But less punishing. Use more sexdrive and SLC

                if (Rand.Value < steamySuccessChance)
                {
                    opinionToGive = 1f;
                    if (successScore < hookupChance)
                    {
                        shouldHookup = true;
                    }
                }
                else
                {
                    opinionToGive = -1f;
                }

            }
            //Give mood thought

            //Give opinion thought
            
            //On hard shutdown, give rebuff thought, which should shutdown any more attempts at flirting too.
            return;
        }
    }
}
