using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    //Hookups run Intimacy's own driver, so only JoinInBed still reaches these.
    [HarmonyPatch(typeof(RPR_Hookup_SexBase), nameof(RPR_Hookup_SexBase.GiveMemory))]
    public static class RPR_Hookup_SexBase_GiveMemory_Patch
    {
        public static void Postfix(Pawn pawn)
        {
            CommonChecks.TryGainIntimacy(pawn, CommonChecks.intimacyFromLovin);
        }
    }

    //Both pawns run the driver. Intimacy rolls once per act, and handles contraceptives and its multiplier.
    [HarmonyPatch(typeof(RPR_Hookup_SexBase), nameof(RPR_Hookup_SexBase.PregnancyCheck))]
    public static class RPR_Hookup_SexBase_PregnancyCheck_Patch
    {
        public static bool Prefix(RPR_Hookup_SexBase __instance, Pawn pawn, Pawn partner)
        {
            if (__instance.isInitiator && ModsConfig.BiotechActive) SexUtilities.DoPregnancy(pawn, partner);
            return false;
        }
    }

    // JoinInBed still runs ours, so set the wait the way Intimacy's sex does.
    [HarmonyPatch(typeof(RPR_HookupDriver), nameof(RPR_HookupDriver.ApplyTickCooldown))]
    public static class RPR_HookupDriver_ApplyTickCooldown_Patch
    {
        public static bool Prefix(Pawn pawn)
        {
            SexUtilities.GenerateNextCanLovinTick(pawn);
            return false;
        }
    }
}
