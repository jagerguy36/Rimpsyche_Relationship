using BetterRomance;
using HarmonyLib;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    //WBR's ordered hookup is off.
    [HarmonyPatch(typeof(HookupUtility), nameof(HookupUtility.CanDrawTryHookup))]
    public static class HookupUtility_CanDrawTryHookup_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            __result = false;
            return false;
        }
    }
}
