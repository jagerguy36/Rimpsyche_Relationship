using HarmonyLib;
using rjw;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RJW
{

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.WantsAndCanDoLovin))]
    public static class RPR_LovinUtility_WantsAndCanDoLovin_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner)
        {
            __result = RJW_WantsAndCanDoLovin(pawn, partner);
            return false;
        }
        public static bool RJW_WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            if (!pawn.HasParts()) return false; // For some reason RJW only checks this for the initiator.
            //if (!SexUtility.ReadyForHookup(pawn)) return false; // 1. checks the timetable, if it is work time follow the mod setting. 2 stops excessive scan in RJW. >> Not needed here because our scehdule check does not allow work time anyway and our approach is based on interaction.
            if (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)) return false; // canLovinTick check with Need Overriding
            if (!CasualSex_Helper.CanTargetHookup(pawn, partner)) return false; // Checks RJW settings. Also does the same thing as above for the partner
            if (!CasualSex_Helper.CanHaveSex(pawn) || !CasualSex_Helper.CanHaveSex(partner)) return false; // check for parts. Does can_do_loving(Race and Age Check) internally
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            return xxx.need_some_sex(pawn) > 1f || xxx.need_some_sex(partner) > 1f; //RJW only requires sexneed to go below for initiator. Since during the flirt either could suggest hookup, we're checking or relation.
        }
    }
}
