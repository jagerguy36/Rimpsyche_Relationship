using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    public static class RPR_RJW_Utility
    {
        public static bool RJW_CanHaveSexNow(Pawn pawn, Pawn partner)
        {
            if (!pawn.HasParts()) return false;
            //if (!SexUtility.ReadyForHookup(pawn)) return false; //This is to stop excessive scan in RJW. Not needed here because ours is based on interaction.
            if (!xxx.is_frustrated(pawn) && (!SexUtility.ReadyForLovin(pawn))) return false;
            if (!xxx.is_frustrated(partner) && (!SexUtility.ReadyForLovin(partner))) return false;
            if (!CasualSex_Helper.CanHaveSex(pawn)) return false;
            if (!CasualSex_Helper.CanHaveSex(partner)) return false;
            return true;
        }
    }
}
