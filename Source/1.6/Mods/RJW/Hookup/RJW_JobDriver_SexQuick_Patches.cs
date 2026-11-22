using HarmonyLib;
using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(JobDriver_SexQuick), nameof(JobDriver_SexQuick.TryMakePreToilReservations))]
    public static class RJW_JobDriver_SexQuick_TryMakePreToilReservations_Patch
    {
        public static void Postfix(bool __result, JobDriver_SexQuick __instance)
        {
            if (!__result) return; //Failed reservation.
            Log.Message($"leased pawn {__instance.pawn.LabelShort} and {__instance.Partner.LabelShort}");
            __instance.pawn.compPsyche()?.TryClaimBusy();
            __instance.Partner.compPsyche()?.TryClaimBusy();
        }
    }
    [HarmonyPatch(typeof(JobDriver_SexQuick), "MakeNewToils")]
    public static class RJW_JobDriver_SexQuick_MakeNewToils_Patch
    {
        public static void Prefix(JobDriver_SexQuick __instance)
        {
            __instance.AddFinishAction((condition) => {
                __instance.pawn.compPsyche()?.ReleaseBusy();
                __instance.Partner.compPsyche()?.ReleaseBusy();
                Log.Message($"released pawn {__instance.pawn.LabelShort} and {__instance.Partner.LabelShort}");
            });
        }
    }
}
