using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(RPR_InteractionWorker_ShowAffection), nameof(RPR_InteractionWorker_ShowAffection.Interacted))]
    public static class RPR_InteractionWorker_ShowAffection_Interacted_Patch
    {
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            CommonChecks.TryGainSocialIntimacy(initiator, 0.02f);
            CommonChecks.TryGainSocialIntimacy(recipient, 0.02f);
        }
    }
    [HarmonyPatch(typeof(RPR_InteractionWorker_Flirt), nameof(RPR_InteractionWorker_Flirt.Interacted))]
    public static class RPR_InteractionWorker_Flirt_Interacted_Patch
    {
        //TODO: only for succesful
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            CommonChecks.TryGainSocialIntimacy(initiator, 0.02f);
            CommonChecks.TryGainSocialIntimacy(recipient, 0.02f);
        }
    }
}
