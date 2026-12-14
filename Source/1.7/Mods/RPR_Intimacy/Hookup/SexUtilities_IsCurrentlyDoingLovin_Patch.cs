using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(SexUtilities), nameof(SexUtilities.IsCurrentlyDoingLovin))]
    public static class SexUtilities_IsCurrentlyDoingLovin_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn)
        {
            if (!__result && pawn.jobs?.curDriver is RPR_HookupDriver) __result = true;
        }
    }
}
