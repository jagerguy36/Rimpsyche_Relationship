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
            CommonChecks.TryGainSocialIntimacy(initiator, 0.03f);
            CommonChecks.TryGainSocialIntimacy(recipient, 0.03f);
        }
    }
    //comms chatting gives 0.00008 per tick (0.2 per hour). a hangout lasts about an hour.
    //Each pawn's driver calls the hook, so each adds its own side.
    [HarmonyPatch(typeof(RPR_HangoutDriver), nameof(RPR_HangoutDriver.HangoutTimeSpent))]
    public static class RPR_HangoutDriver_HangoutTimeSpent_Patch
    {
        public static void Postfix(Pawn pawn, float share)
        {
            CommonChecks.TryGainSocialIntimacy(pawn, 0.2f * share);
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
    //Same as conversation.
    [HarmonyPatch(typeof(RPR_InteractionWorker_GoHangout), nameof(RPR_InteractionWorker_GoHangout.ShareFriendlyMoment))]
    public static class RPR_InteractionWorker_GoHangout_ShareFriendlyMoment_Patch
    {
        public static void Postfix(Pawn initiator, Pawn recipient)
        {
            CommonChecks.TryGainSocialIntimacy(initiator, 0.01f);
            CommonChecks.TryGainSocialIntimacy(recipient, 0.01f);
        }
    }
}
