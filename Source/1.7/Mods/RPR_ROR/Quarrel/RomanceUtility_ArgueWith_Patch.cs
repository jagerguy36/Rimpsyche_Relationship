using HarmonyLib;
using RomanceOnTheRim;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    [HarmonyPatch(typeof(RomanceUtility), nameof(RomanceUtility.ArgueWith))]
    public static class RomanceUtility_ArgueWith_Patch
    {
        public static void Postfix(Pawn pawn, Pawn target, bool isArgument)
        {
            if (pawn.jobs?.curDriver is not RPR_HangoutDriver driver || driver.Partner != target) return;
            if (target.jobs?.curDriver is not RPR_HangoutDriver partnerDriver || partnerDriver.Partner != pawn) return;
            float penalty = isArgument ? -4f : -9.6f;
            driver.score += penalty;
            partnerDriver.score += penalty;
            driver.convoCount += 1;
        }
    }
}
