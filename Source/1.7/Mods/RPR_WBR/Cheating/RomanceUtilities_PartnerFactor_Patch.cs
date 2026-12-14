using BetterRomance;
using HarmonyLib;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    //WBR's prefix replaces vanilla PartnerFactor.
    [HarmonyPatch(typeof(RomanceUtilities), nameof(RomanceUtilities.PartnerFactor), new[] { typeof(Pawn), typeof(Pawn), typeof(bool) })]
    public static class RomanceUtilities_PartnerFactor_Patch
    {
        public static void Postfix(ref float __result, Pawn cheater, Pawn partner, bool forRomance)
        {
            if (!forRomance || partner == null) return;
            if (cheater.relations.DirectRelationExists(DefOfRPR.RPR_Lovefriend, partner)) __result *= 0.65f;
        }
    }
}
