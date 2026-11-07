using HarmonyLib;
using RimWorld;
using rjw;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(JobGiver_GetRest_TryGiveJob_Patch), nameof(JobGiver_GetRest_TryGiveJob_Patch.TryGiveJoinInBedJob))]
    public static class RJW_JobGiver_GetRest_TryGiveJoinInBedJob_Patch
    {
        public static bool Prefix(ref Job __result, Building_Bed bed, Pawn partner)
        {
            if (!RJWSettings.override_lovin) return true;
            __result = Rand.Chance(Mathf.Clamp01(RPR_LovinUtility.JoinInBedReceptiveFactor(partner))) ? JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedEntry, partner, bed) : null;
            return false;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.JoinInBedReceptiveFactor))]
    public static class RJW_RPR_LovinUtility_JoinInBedReceptiveFactor_Patch
    {
        public static bool Prefix(ref float __result, Pawn partner)
        {
            float drive = xxx.get_sex_drive(partner);
            //Remove rest related nerf from RJW's drive calculation for join in bed.
            var parts = RJWStatDefOf.SexFrequency.parts;
            if (parts != null)
            {
                StatRequest req = StatRequest.For(partner);
                for (int i = 0; i < parts.Count; i++)
                {
                    if (parts[i] is not StatPart_Rest && parts[i] is not StatPart_Resting) continue;
                    float factor = 1f;
                    parts[i].TransformValue(req, ref factor);
                    if (factor > 0f) drive /= factor;
                }
            }
            __result = RPR_LovinUtility.ReceptiveFactor(partner, drive);
            return false;
        }
    }
    //RJW's own bed lovin. Keeps the partner lying and queues their LayDown afterwards.
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.StartJoinInBedSex))]
    public static class RJW_RPR_LovinUtility_StartJoinInBedSex_Patch
    {
        public static bool Prefix(ref bool __result, Pawn joiner, Pawn partner, Building_Bed bed)
        {
            joiner.jobs.StartJob(JobMaker.MakeJob(xxx.casual_sex, partner, bed), JobCondition.Succeeded, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            __result = true;
            return false;
        }
    }
    //Busy while RJW's bed lovin runs.
    [HarmonyPatch(typeof(JobDriver_JoinInBed), nameof(JobDriver_JoinInBed.TryMakePreToilReservations))]
    public static class RJW_JobDriver_JoinInBed_TryMakePreToilReservations_Patch
    {
        public static void Postfix(bool __result, JobDriver_JoinInBed __instance)
        {
            if (!__result) return;
            __instance.pawn.compPsyche()?.TryClaimBusy();
            __instance.Partner.compPsyche()?.TryClaimBusy();
        }
    }
    [HarmonyPatch(typeof(JobDriver_JoinInBed), "MakeNewToils")]
    public static class RJW_JobDriver_JoinInBed_MakeNewToils_Patch
    {
        public static void Prefix(JobDriver_JoinInBed __instance)
        {
            __instance.AddFinishAction((condition) =>
            {
                __instance.pawn.compPsyche()?.ReleaseBusy();
                __instance.Partner.compPsyche()?.ReleaseBusy();
            });
        }
    }
    // With RJW override_lovin off, JoinInBed lovin runs under RJW. So it should be patched to match RJW handling vanilla lovin (patch_lovin.cs)
    // RJW aftersex and sex need satisfaction, and RJW's pregnancy handling
    [HarmonyPatch(typeof(RPR_Hookup_SexBase), nameof(RPR_Hookup_SexBase.PregnancyCheck))]
    public static class RJW_RPR_Hookup_SexBase_PregnancyCheck_Patch
    {
        public static bool Prefix(RPR_Hookup_SexBase __instance, Pawn pawn, Pawn partner)
        {
            SexProps props = SexUtility.SelectSextype(pawn, partner, false, false);
            props.isRevese = props.interaction.HasInteractionTag(SexInteractionTag.Reverse);
            props.isCoreLovin = true; // Makes RJW's Aftersex run its impregnation.
            if (__instance.isInitiator) SexUtility.ProcessSex(props); // Once per act. Records, trait gain, pregnancy etc.
            SexUtility.SatisfyPersonal(props); // Each pawn's driver satisfies its own pawn.
            return !(PregnancyHelper.HumanlikePregnancyPossible(pawn, partner) && xxx.is_human(pawn) && xxx.is_human(partner)); //This condition means RJW's Aftersex didn't run its impregnation, so vanilla impregnation should run.
        }
    }
}
