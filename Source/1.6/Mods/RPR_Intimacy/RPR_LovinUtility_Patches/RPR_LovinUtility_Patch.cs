using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.NeedyForHookup))]
    public static class RPR_LovinUtility_NeedyForHookup_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn)
        {
            Need_Intimacy need_Intimacy = pawn.needs.TryGetNeed<Need_Intimacy>();
            //No need: fall back to our own rule.
            if (need_Intimacy == null) return true;

            if (CommonChecks.IsNeedy(pawn))
            {
                if (need_Intimacy.CurLevelPercentage >= 0.9f)
                {
                    __result = false;
                    return false;
                }
            }
            else if (need_Intimacy.CurLevelPercentage >= 0.7f)
            {
                __result = false;
                return false;
            }
            __result = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.GetSexNeed))]
    public static class RPR_LovinUtility_GetSexNeed_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            if (pawn.needs.TryGetNeed<Need_Intimacy>(out var needSex))
            {
                __result = needSex.CurLevel;
                return false;
            }
            return true;
        }
    }

    //TODO: check balance
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.SteamyNeedFactor))]
    public static class RPR_LovinUtility_SteamyNeedFactor_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            if (pawn.needs.TryGetNeed<Need_Intimacy>(out var needSex))
            {
                __result = 1f + 0.2f * (0.5f - needSex.CurLevel); // 0.9 (satisfied) ~ [1 at 0.5] ~ 1.1 (needy).
                return false;
            }
            return true;
        }
    }

    //TODO: check again
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.CanHookupNow))]
    public static class RPR_LovinUtility_CanHookupNow_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner)
        {
            var canPawnLoveNow = SexUtilities.CanEverDoLovin(pawn) && SexUtilities.CanCurrentlyDoLovin(pawn);
            var partnerGoodForLovin = SexUtilities.IsSuitableLovinPartnerFor(pawn, partner);
            __result = canPawnLoveNow && partnerGoodForLovin;
            return false;
        }
    }
}
