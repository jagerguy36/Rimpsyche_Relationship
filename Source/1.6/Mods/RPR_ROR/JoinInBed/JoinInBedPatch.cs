using HarmonyLib;
using RomanceOnTheRim;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{

    [HarmonyPatch(typeof(RPR_BedJoiningUtility), nameof(RPR_BedJoiningUtility.WantsToJoinInBed))]
    public static class ROR_RPR_BedJoiningUtility_WantsToJoinInBed_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn, ref bool sleepOnly)
        {
            if (__result) return;
            if (pawn.HasActiveRomanceNeed(out var need) && need.CurCategory < RomanceDesireCategory.Intermediate)
            {
                __result = true;
                sleepOnly = true; //__result was false: no sex
            }
        }
    }
}
