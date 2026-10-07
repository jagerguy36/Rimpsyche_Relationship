using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_SweetTalk : InteractionWorker
    {
        //TODO actual implementation
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            if (!initPsyche.Sexuality.TryGetRomanticRelationDef(recipient, out var relationDef)) return 0f;
            if (RelationshipDatabase.NonCommittedRelationsHash.Contains(relationDef)) return 0f;
            return 0f;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            return;
        }

        private const int LongingStartTicks = 60000; //one day
        private const int LongingFullTicks  = 4 * 60000; //four day
        private static float DateChance(Pawn a, Pawn b)
        {
            float availability = Availability(a) * Availability(b);
            if (availability <= 0f) return 0f;

            float longing = Mathf.InverseLerp(LongingStartTicks, LongingFullTicks, TicksSinceLastHangoutWith(a, b));
            return availability * longing;
        }

        private static float Availability(Pawn p)
        {
            TimeAssignmentDef slot = p.timetable?.CurrentAssignment;
            if (slot == TimeAssignmentDefOf.Joy) return 1f;
            if (slot == TimeAssignmentDefOf.Anything || slot == null) return 0.8f;
            return 0f;
        }

        private static int TicksSinceLastHangoutWith(Pawn pawn, Pawn partner)
        {
            List<Thought_Memory> memories = pawn.needs?.mood?.thoughts?.memories?.Memories;
            if (memories == null) return int.MaxValue;

            int newest = int.MaxValue;
            for (int i = 0; i < memories.Count; i++)
            {
                Thought_Memory m = memories[i];
                if (m.def == DefOfRPR.RPR_HadHangout && m.otherPawn == partner && m.age < newest)
                    newest = m.age;
            }
            return newest;
        }
    }
}