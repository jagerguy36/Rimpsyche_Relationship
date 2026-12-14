using HarmonyLib;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    //Intimacy's polycule precepts: lovin between pawns who share a committed partner is approved
    [HarmonyPatch(typeof(RPR_Utility), nameof(RPR_Utility.PartnerMindsAct))]
    public static class RPR_Utility_PartnerMindsAct_Patch
    {
        private static PreceptDef haremPlay;
        private static PreceptDef haremPlayIfCommited;
        public static bool Prepare()
        {
            haremPlay = DefDatabase<PreceptDef>.GetNamedSilentFail("SEX_Lovin_HaremPlay");
            haremPlayIfCommited = DefDatabase<PreceptDef>.GetNamedSilentFail("SEX_Lovin_HaremPlayIfCommited");
            return haremPlay != null && haremPlayIfCommited != null;
        }
        public static void Postfix(ref bool __result, Pawn partner, Pawn newPartner)
        {
            if (!__result) return;
            var ideo = partner.Ideo;
            if (ideo == null || (!ideo.HasPrecept(haremPlay) && !ideo.HasPrecept(haremPlayIfCommited))) return;
            if (LovePartnerRelationUtility.LovePartnerRelationExists(newPartner, partner)) __result = false;
        }
    }
}
