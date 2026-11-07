using HarmonyLib;
using rjw;
using UnityEngine;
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
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.GetSexdrive))]
    public static class RJW_RPR_LovinUtility_GetSexdrive_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            __result = xxx.get_sex_drive(pawn); // SexFrequency stat: fertility(age + etc), race, hunger etc. No Biotech libido gene effect though
            return false;
        }
    }
    [HarmonyPatch(typeof(RPR_InteractionWorker_ShowAffection), nameof(RPR_InteractionWorker_ShowAffection.HookupUrgency))]
    public static class RJW_RPR_InteractionWorker_ShowAffection_HookupUrgency_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            if (pawn.needs.TryGetNeed<Need_Sex>(out var needSex))
            {
                // xxx.need_sex | not needy: 0, frustrated: 1
                float hornyBound = RJWSettings.sexneed_fix ? needSex.thresh_horny() : needSex.thresh_neutral(); // 0.25 | 0.5
                float frustratedBound = RJWSettings.sexneed_fix ? needSex.thresh_frustrated() : needSex.thresh_horny(); // 0.05 | 0.25
                __result = Mathf.InverseLerp(hornyBound, frustratedBound, needSex.CurLevel);
                return false;
            }
            return true;
        }
    }
}
