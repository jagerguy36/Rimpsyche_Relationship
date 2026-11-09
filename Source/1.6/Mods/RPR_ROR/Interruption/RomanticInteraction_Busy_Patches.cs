using HarmonyLib;
using RomanceOnTheRim;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    [HarmonyPatch(typeof(RomanticInteractionUtility), nameof(RomanticInteractionUtility.CanTriggerRomanticInteraction))]
    public static class RomanticInteractionUtility_CanTriggerRomanticInteraction_Patch
    {
        public static bool Prefix(ref bool __result, Pawn initiator, Pawn recipient)
        {
            if (initiator.compPsyche()?.IsBusy == true || recipient?.compPsyche()?.IsBusy == true)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(KissUtility), nameof(KissUtility.SafelySuspendedForKissing))]
    public static class KissUtility_SafelySuspendedForKissing_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn)
        {
            if (pawn.compPsyche()?.IsBusy == true)
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
}
