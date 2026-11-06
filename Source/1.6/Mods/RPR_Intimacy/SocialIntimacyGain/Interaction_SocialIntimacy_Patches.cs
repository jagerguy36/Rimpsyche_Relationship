using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(RPR_InteractionWorker_ShowAffection), "ShowAffection")]
    public static class RPR_InteractionWorker_ShowAffection_ShowAffection_Patch
    {
        public static void Postfix(Pawn initiator, Pawn recipient, bool positive)
        {
            if (!positive) return;
            CommonChecks.TryGainSocialIntimacy(initiator, 0.02f);
            CommonChecks.TryGainSocialIntimacy(recipient, 0.02f);
        }
    }
    [HarmonyPatch(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.ResolveSuccess))]
    public static class RPR_FlirtUtility_ResolveSuccess_Patch
    {
        public static void Postfix(Pawn init, Pawn reci)
        {
            CommonChecks.TryGainSocialIntimacy(init, 0.02f);
            CommonChecks.TryGainSocialIntimacy(reci, 0.02f);
        }
    }
}
