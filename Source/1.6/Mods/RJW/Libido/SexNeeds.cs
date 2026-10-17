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
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.WantsAndCanDoLovin))]
    public static class RJW_RPR_LovinUtility_WantsAndCanDoLovin_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner)
        {
            __result = RJW_WantsAndCanDoLovin(pawn, partner);
            return false;
        }
        public static bool RJW_WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            if (!pawn.HasParts()) return false; // For some reason RJW only checks this for the initiator.
            //if (!SexUtility.ReadyForHookup(pawn)) return false; // This is to stop excessive scan in RJW. Not needed here because ours is based on interaction.
            if (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)) return false; // canLovinTick check with Need Overriding
            if (!CasualSex_Helper.CanTargetHookup(pawn, partner)) return false; // Checks RJW settings. Also does the same thing as above for the partner
            if (!CasualSex_Helper.CanHaveSex(pawn) || !CasualSex_Helper.CanHaveSex(partner)) return false; // check for parts. Does can_do_loving(Race and Age Check) internally
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            return xxx.need_some_sex(pawn) > 1f || xxx.need_some_sex(partner) > 1f; //RJW only requires sexneed to go below for initiator. Since during the flirt either could suggest hookup, we're checking or relation.
        }
    }
}
