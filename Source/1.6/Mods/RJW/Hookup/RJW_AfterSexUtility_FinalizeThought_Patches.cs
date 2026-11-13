using HarmonyLib;
using RimWorld;
using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(AfterSexUtility), nameof(AfterSexUtility.FinalizeThought))]
    public static class AfterSexUtility_FinalizeThought_Patch
    {
        public static void Postfix(ThoughtDef thoughtgain, Pawn pawn, Pawn partner)
        {
            if (thoughtgain != ThoughtDefOf.GotSomeLovin) return;
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled != true || partner.compPsyche()?.Enabled != true) return;
            pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
            pawnPsyche.Relationship.RegisterRomanceInteraction(partner);
        }
    }
}
