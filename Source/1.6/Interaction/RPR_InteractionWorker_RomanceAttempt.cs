using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    //TODO: Clean up. Vanilla RomanceAttempt is actually 'ask to move in' now.
    //This interaction handles transition to the Vanilla Lovers system.
    public class RPR_InteractionWorker_RomanceAttempt : InteractionWorker
    {
        public static int durationTick = DefOfRPR.RPR_Smitten.DurationTicks;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            DirectPawnRelation directRelation = initiator.relations.GetDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            if (directRelation == null)
            {
                return 0f;
            }
            //This should use custom chance.
            //RomanceWorker.RandomSelectionWeight should only be called when checking for LF relationship, as it checks for existing lovers relationsihp.
            //Further relationship after LF stage assumes it has gone over any requirement checks from RomanceWorker and only concerns with probability.
            // float RomanceSelectionChance = RelationUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            float RomanceSelectionChance = 0.5f; //TODO: actually implement the logic
            //Probably Relationship and how long they had been BF/LF for should be accounted for.
            int initOpinion = initiator.relations.OpinionOf(recipient);
            float opinionMult = Mathf.InverseLerp(5f, 100f, initOpinion);
            return RomanceSelectionChance * opinionMult;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {

            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            // initiator.relations.RemoveDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            // This should be transpiled into Interacted.
            // RelationUtility.RomanceWorker.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets); [X]

            // Don't use vanilla RomanceAttempt.interacted here, as that was already done when creating LF relation.
            // Here it should only set the relationship to Lovers, and readjust bed sharing and assignment.
        }
    }
}
