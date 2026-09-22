using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    //This interaction handles transition form Date to LFs
    public class RPR_InteractionWorker_MakeOfficial : InteractionWorker
    {
        public static int durationTick = DefOfRPR.RPR_Smitten.DurationTicks;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            DirectPawnRelation directRelation = initiator.relations.GetDirectRelation(DefOfRPR.RPR_Date, recipient);
            if (directRelation == null)
            {
                return 0f;
            }
            float RomanceSelectionChance = RPR_FlirtUtility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            int initOpinion = initiator.relations.OpinionOf(recipient);
            float opinionMult = Mathf.InverseLerp(5f, 100f, initOpinion);
            return RomanceSelectionChance * opinionMult;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            //Use transpiler to make this about BF/GF and remove the asign bed
            //Think how the tale will be decided TaleRecorder.
            //RecordTale(TaleDefOf.BecameLover, initiator, recipient); might need to be transpiled
            //initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, recipient); <- should remove ex-bf/gf
            RPR_FlirtUtility.RomanceWorker.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef, out lookTargets);
            //Afterwards, clean up LB, SH, D. If there is still lover slot, then lowest rank -> opinion pawn should be cast out
        }
    }
}
