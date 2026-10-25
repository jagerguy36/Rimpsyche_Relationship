using HarmonyLib;
using rjw;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.NeedyForHookup))]
    public static class RPR_LovinUtility_NeedyForHookup_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn)
        {
            __result = xxx.need_some_sex(pawn) > 1f; // RJW's horny or frustrated, the need RJW's casual sex think tree requires of the initiator.
            return false;
        }
    }

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.CanHookupNow))]
    public static class RPR_LovinUtility_CanHookupNow_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner)
        {
            __result = RJW_CanHookupNow(pawn, partner);
            return false;
        }
        public static bool RJW_CanHookupNow(Pawn pawn, Pawn partner)
        {
            if (!pawn.HasParts()) return false; // For some reason RJW only checks this for the initiator.
            //if (!SexUtility.ReadyForHookup(pawn)) return false; // 1. checks the timetable, if it is work time follow the mod setting. 2 stops excessive scan in RJW. >> Not needed here because our scehdule check does not allow work time anyway and our approach is based on interaction.
            if (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)) return false; // canLovinTick check with Need Overriding
            if (!CasualSex_Helper.CanTargetHookup(pawn, partner)) return false; // Checks RJW settings. Also does the same thing as above for the partner
            if (!CasualSex_Helper.CanHaveSex(pawn) || !CasualSex_Helper.CanHaveSex(partner)) return false; // check for parts. Does can_do_loving(Race and Age Check) internally
            if (!pawn.health.capacities.CanBeAwake || !partner.health.capacities.CanBeAwake) return false; // JoinInBed does not go through CanDoActivitiesNow (and its PawnHealthyEnough that checks PawnHealthState.Mobile), so we check it here.
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            if (!RPR_LovinUtility.IdeoAllowsLovin(pawn, partner)) return false; // Not an RJW check, but added for consistency
            return true;
        }
    }
}
