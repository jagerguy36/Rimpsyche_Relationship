using HarmonyLib;
using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(JobDriver_SexQuick), "MakeNewToils")]
    public static class RJW_JobDriver_SexQuick_MakeNewToils_Patch
    {
        public static void Prefix(JobDriver_SexQuick __instance)
        {
            Log.Message($"leased pawn {__instance.pawn.LabelShort} and {__instance.Partner?.LabelShort}");
            __instance.pawn.compPsyche()?.TryClaimBusy();
            __instance.Partner.compPsyche()?.TryClaimBusy();
            __instance.AddFinishAction((condition) => {
                __instance.pawn.compPsyche()?.ReleaseBusy();
                __instance.Partner.compPsyche()?.ReleaseBusy();
                Log.Message($"released pawn {__instance.pawn.LabelShort} and {__instance.Partner?.LabelShort}");
            });
        }
    }
}
