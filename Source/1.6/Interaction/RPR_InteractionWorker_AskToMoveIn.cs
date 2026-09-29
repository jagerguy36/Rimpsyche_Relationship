using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    //TODO: Actual Implementation
    public class RPR_InteractionWorker_AskToMoveIn : InteractionWorker
    {
        public const int YearTick = 60 * 60000;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            DirectPawnRelation directRelation = initiator.relations.GetDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
            if (directRelation == null)
            {
                return 0f;
            }

            int InRelationshipTick = Find.TickManager.TicksGame - directRelation.startTicks;
            float datedPeriodFactor = InRelationshipTick / YearTick; //Lovefriends typically takes about a year to move in
            float RomanceSelectionChance = RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            return RomanceSelectionChance * datedPeriodFactor;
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
