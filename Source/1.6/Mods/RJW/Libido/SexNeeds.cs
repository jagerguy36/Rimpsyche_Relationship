using HarmonyLib;
using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.GetSexNeed))]
    public static class RJW_RPR_LovinUtility_GetSexNeed_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            if (pawn.needs.TryGetNeed<Need_Sex>(out var needSex))
            {
                __result = needSex.CurLevel;
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.WantsAndCanDoLovin))]
    public static class RJW_RPR_LovinUtility_NeedyForMakeout_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner)
        {
            __result = RPR_RJW_Utility.RJW_WantsAndCanDoLovin(pawn, partner);
            return false;
        }
    }
}
