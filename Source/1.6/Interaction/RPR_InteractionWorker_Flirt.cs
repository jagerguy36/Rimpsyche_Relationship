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
            var initPersonality = initPsyche.Personality;
            var initSexuality = initPsyche.Sexuality;
            var reciPsyche = recipient.compPsyche();
            var reciPersonality = reciPsyche.Personality;
            var reciSexuality = reciPsyche.Sexuality;
            PawnRelationDef relDef = null;
            //General success chance
            //Init success consider: tact,
            //reci success consider: RomanceAttempt SuccessChance

            //Sweet Chance
            float initLoyalty = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty); //-1~1
            float initAuthenticity = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Authenticity); //-1~1
            float sweetPersonalityFactor = 1f + initLoyalty * 0.1f + initAuthenticity * 0.05f;
            float randCompat = Rimpsyche_Utility.GetRandomCompatibility(initPsyche, reciPsyche); //0~2.75 || 1 when average is 8
            float relation = initSexuality.GetRelationshipWith(recipient); // 0~1
            
            float sweetScore = 1f;

            //If sweeet score cannot reach where conversation gives at least 5 on average, don't try sweet.
            //
            
            //Steamy Chance
            float initPropriety = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
            float initPlayfulness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1
            float initAggressiveness = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyhce_Aggressiveness); // -1~1
            float initConfidence = initPersonality.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1
            float initSexdrive = initSexuality.GetAdjustedSexdrive(); //0~1.5

            float steamyScore = 1f;

            if (initSexuality.TryGetRomanticRelationDef(recipient, out relDef))
            {
                if (relDef == DefOfRPR.RPR_Lovebuddy)
                {
                    //LoveBuddy logic is handled on the steamy interaction side so leave this empty
                }
                else //Sweetheart or Date+
                {
                    //Get Sweet Interaction Success Chance.
                    //It becomes higher then compared to normal (essenstially, remove the fail chance and stretch the prob over normal/success)
                    //If fail -> Only get flirted successful mood
                    //If success -> Ask to hang out
                }
                return;
            }
            //Case No relationship or LoveBuddy
            //Random Selection Chance has chosen that this pawn wants some kind of relationship with the recipient.
            //Now we need to decide if they want to be sweet or steamy
            //Sweet: consider loyal, authenticity(minor), also check for possible alignment, since Sweet will likely lead to More serious relationship.
            //Sweet should also consider relationship.
            //Steamy: consider uninhibited, playfulness(minor), sexdrive, aggressiveness, confidence
            //Steamy should also consider how mtblovin calculates tick (younger, sexually active pawns will more likely to choose sexy)
            if (steamyScore <= sweetScore)
            {
                //Sweet
                //Get Sweet Score
                    //Case love body
                    //(Love buddy can enter here if their relationship pushse sweetScore above the steamyScore)
                    //If Sweet score below catastrophic fail threshold -> Gentle let down. (Will prevent romance for some time)
                    //If Sweet score below fail threshold -> flirted
                    //If Sweet score above success threshold -> Ask to hang out
                    //If in-between: -> makeout
                //If Sweet Score below fail threshold -> Gentle let down.
                //If Sweet Score above success threshold -> Ask to hang out
                //If in-beetween: get flirted successful mood
            }
            else
            {
                //Steamy
                //Get Steamy Score
                //If (relDef == DefOfRPR.RPR_Lovebuddy) then score becomes higher
                //If Steamy Score below fail threshold -> Rebuff.
                //If Steamy Score above success threshold -> Ask to make out
                //If in-beetween: get flirted successful mood
            }

            return;
        }
    }
}
