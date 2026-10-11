using rjw;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RJW
{
    public static class RPR_RJW_Utility
    {
        public static bool RJW_WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            if (!pawn.HasParts()) return false; // For some reason RJW only checks this for the initiator.
            //if (!SexUtility.ReadyForHookup(pawn)) return false; // This is to stop excessive scan in RJW. Not needed here because ours is based on interaction.
            if (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)) return false; // canLovinTick check with Need Overriding
            if (!CasualSex_Helper.CanTargetHookup(pawn, partner)) return false; // Checks RJW settings. Also does the same thing as above for the partner
            if (!CasualSex_Helper.CanHaveSex(pawn) || !CasualSex_Helper.CanHaveSex(partner)) return false; // check for parts. Does can_do_loving(Race and Age Check) internally
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            return xxx.is_hornyorfrustrated(pawn) || xxx.is_hornyorfrustrated(partner); //RJW only requires sexneed to go below for initiator. Since during the flirt either could suggest hookup, we're checking or relation.
        }
    }
}
