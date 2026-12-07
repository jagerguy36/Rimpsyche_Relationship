using BetterRomance;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    //Fix WBR's selection bug (otherwise the steamy path gets penalized too much)
    //(true, true) so only the selection weight gets affected. (PartnerFactor uses only the chance, not the result).
    [HarmonyPatch(typeof(RomanceUtilities), nameof(RomanceUtilities.WillPawnContinue))]
    public static class RomanceUtilities_WillPawnContinue_Patch
    {
        public static void Postfix(ref bool __result, bool forRomance, bool excludeCheatingPrecept)
        {
            if (forRomance && excludeCheatingPrecept) __result = true;
        }
    }

    //Since we remove the rand WillPawnCheat drop, we apply the chance instead.
    //The average is kept the same
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
    [HarmonyAfter("rimworld.divineDerivative.romance")] // After WBR's ROR precept postfix clamps == Clamp01(w * 1.5) * c.
    public static class InteractionWorker_RomanceAttempt_RandomSelectionWeight_Patch
    {
        public static void Postfix(ref float __result, Pawn initiator, Pawn recipient)
        {
            if (__result <= 0f) return;
            RomanceUtilities.WillPawnContinue(initiator, recipient, out float chance, true, true);
            __result *= Mathf.Min(1f, chance);
        }
    }
}
