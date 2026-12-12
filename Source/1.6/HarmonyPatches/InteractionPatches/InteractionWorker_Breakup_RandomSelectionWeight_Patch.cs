using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_Breakup), nameof(InteractionWorker_Breakup.RandomSelectionWeight))]
    public static class InteractionWorker_Breakup_RandomSelectionWeight_Patch
    {
        private const float CheatedBreakupStrength = 4f;
        private static readonly List<ISocialThought> tmpSocialThoughts = new List<ISocialThought>();
        public static void Postfix(ref float __result, Pawn initiator, Pawn recipient)
        {
            if (__result <= 0f) return;
            var thoughts = initiator.needs?.mood?.thoughts;
            if (thoughts == null) return;
            tmpSocialThoughts.Clear();
            thoughts.situational.AppendSocialThoughts(recipient, tmpSocialThoughts);
            for (int i = 0; i < tmpSocialThoughts.Count; i++)
            {
                if (((Thought)tmpSocialThoughts[i]).def != DefOfRPR.Affair) continue;
                float psycheFactor = 1f;
                var initPsyche = initiator.compPsyche();
                if (initPsyche?.Enabled == true) psycheFactor = initPsyche.Evaluate(RelationshipFormula.RPR_CheatedBreakupFactor);
                __result *= 1f + CheatedBreakupStrength * psycheFactor;
                break;
            }
            tmpSocialThoughts.Clear();
        }
    }
}
