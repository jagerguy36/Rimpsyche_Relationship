using HarmonyLib;
using rjw;
using Verse;
using Verse.AI;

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
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.GetSexdrive))]
    public static class RJW_RPR_LovinUtility_GetSexdrive_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            __result = xxx.get_sex_drive(pawn); // TODO: look into rjw sex drive and Biotech libido again. +) age??
            return false;
        }
    }
}
