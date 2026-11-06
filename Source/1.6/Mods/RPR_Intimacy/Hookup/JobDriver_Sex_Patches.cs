using HarmonyLib;
using LoveyDoveySexWithEuterpe;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    //Both pawns run a JobDriver_Sex, so each driver handles its own pawn.
    [HarmonyPatch(typeof(JobDriver_Sex), nameof(JobDriver_Sex.TryMakePreToilReservations))]
    public static class JobDriver_Sex_TryMakePreToilReservations_Patch
    {
        public static void Postfix(JobDriver_Sex __instance)
        {
            __instance.pawn.compPsyche()?.TryClaimBusy();
        }
    }
    [HarmonyPatch(typeof(JobDriver_Sex), "MakeNewToils")]
    public static class JobDriver_Sex_MakeNewToils_Patch
    {
        public static void Prefix(JobDriver_Sex __instance)
        {
            __instance.AddFinishAction((condition) =>
            {
                __instance.pawn.compPsyche()?.ReleaseBusy();
            });
        }
    }
}
