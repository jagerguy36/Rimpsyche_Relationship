using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using RimWorld;
using Verse;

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

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.IdeoAllowsLovin))]
    public static class RPR_LovinUtility_IdeoAllowsLovin_Patch
    {
        public static bool Prefix(ref bool __result, Pawn initiator, Pawn recipient)
        {
            __result = !CommonChecks.IdeologyForbidsLovin(initiator, recipient) && !CommonChecks.IdeologyForbidsLovin(recipient, initiator);
            return false;
        }
    }

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.CanHookupNow))]
    public static class RPR_LovinUtility_CanHookupNow_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn, Pawn partner)
        {
            if (!__result) return;
            __result = false;
            //Intimacy's CanEverDoLovin check.
            if (CommonChecks.HediffsPreventLovin(pawn) || CommonChecks.HediffsPreventLovin(partner)) return;
            if (CommonChecks.HasNoSexTrait(pawn) || CommonChecks.HasNoSexTrait(partner)) return;
            if (!CommonChecks.IsOldEnough(pawn) || !CommonChecks.IsOldEnough(partner)) return;
            if (CommonChecks.IdeoForbidsLovin(pawn) || CommonChecks.IdeoForbidsLovin(partner)) return;
            //Intimacy's CanCurrentlyDoLovin minus drafted/mental/duty/job checks (checked by interaction condition).
            if (IntimacyALovinExpansion.settings.disableIntimacyNeedForNonPlayerFactionPawn && (pawn.Faction != Faction.OfPlayer || partner.Faction != Faction.OfPlayer)) return;
            if (!CommonChecks.IsGenerallyWell(pawn) || !CommonChecks.IsGenerallyWell(partner)) return;
            if (CommonChecks.HediffsTemporarilyPreventLovin(pawn) || CommonChecks.HediffsTemporarilyPreventLovin(partner)) return;
            //From IsSuitableLovinPartnerFor
            if (IntimacyALovinExpansion.settings.limitRepeatedSeductions && SexUtilities.RecentlyTriedToSeduce(pawn, partner)) return;
            __result = true;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.PawnWillingForSteamy))]
    public static class RPR_LovinUtility_PawnWillingForSteamy_Patch
    {
        //Intimacy's IsSuitableLovinPartnerFor minus job checks and vacume check
        public static bool Prefix(ref bool __result, Pawn initiator, Pawn recipient)
        {
            __result = false;
            float sexDisposition = SexUtilities.SexDisposition(initiator, recipient);
            if (sexDisposition < IntimacyALovinExpansion.settings.minChanceForSeduction) return false;
            __result = true;
            return false;
        }
    }
}
