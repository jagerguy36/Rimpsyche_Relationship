using HarmonyLib;
using RimWorld;
using rjw;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(RPR_JobGiver_GetRestJoinPartner), nameof(RPR_JobGiver_GetRestJoinPartner.TryGiveJoinInBedJob))]
    public static class RJW_RPR_JobGiver_GetRestJoinPartner_TryGiveJoinInBedJob_Patch
    {
        public static bool Prefix(ref Job __result, Building_Bed bed, Pawn partner)
        {
            if (!RJWSettings.override_lovin) return true;
            __result = Rand.Chance(Mathf.Clamp01(RPR_BedJoiningUtility.JoinInBedReceptiveFactor(partner))) ? JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedEntry, partner, bed) : null;
            return false;
        }
    }
    [HarmonyPatch(typeof(RPR_BedJoiningUtility), nameof(RPR_BedJoiningUtility.JoinInBedReceptiveFactor))]
    public static class RJW_RPR_BedJoiningUtility_JoinInBedReceptiveFactor_Patch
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
    [HarmonyPatch(typeof(RPR_BedJoiningUtility), nameof(RPR_BedJoiningUtility.StartJoinInBedSex))]
    public static class RJW_RPR_BedJoiningUtility_StartJoinInBedSex_Patch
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
    [HarmonyPatch(typeof(RPR_BedJoiningUtility), nameof(RPR_BedJoiningUtility.JoinedLovinJob))]
    public static class RJW_RPR_BedJoiningUtility_JoinedLovinJob_Patch
    {
        public static bool Prefix(ref Job __result, Job lovinJob)
        {
            if (!RJWSettings.override_lovin) return true; //If rjw does not touch vanilla lovin then let RPR driver run
            __result = lovinJob; //If rjw overrides it then don't touch it and let the patched JobDriver_SexBaseRecieverLoved run.
            return false;
        }
    }
    //Use LayDownAsJoiner for the joining pawn while receiving.
    [HarmonyPatch(typeof(JobDriver_SexBaseRecieverLoved), "MakeSexToil")]
    public static class RJW_JobDriver_SexBaseRecieverLoved_MakeSexToil_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var layDown = AccessTools.Method(typeof(Toils_LayDown), nameof(Toils_LayDown.LayDown));
            var layDownForReceiver = AccessTools.Method(typeof(RJW_JobDriver_SexBaseRecieverLoved_MakeSexToil_Patch), nameof(LayDownForReceiver));
            bool patched = false;
            foreach (var code in instructions)
            {
                if (!patched && code.Calls(layDown))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0); //driver itself as the last argument
                    code.opcode = OpCodes.Call;
                    code.operand = layDownForReceiver;
                    patched = true;
                }
                yield return code;
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] RJW JobDriver_SexBaseRecieverLoved.MakeSexToil: no Toils_LayDown.LayDown call found. Patch had no effect.");
        }
        public static Toil LayDownForReceiver(TargetIndex bedIndex, bool hasBed, bool lookForOtherJobs, bool canSleep, bool gainRestAndHealth, PawnPosture noBedLayingPosture, bool deathrest, JobDriver_Sex driver)
        {
            //Joining pawn: a love partner owns the bed and the receiver doesn't (the RJW partner can be anyone).
            if (driver.job.GetTarget(bedIndex).Thing is Building_Bed bed && !bed.IsOwner(driver.pawn) && RPR_BedJoiningUtility.PartnerOwnsBed(bed, driver.pawn))
                return RPR_BedJoiningUtility.LayDownAsJoiner(bedIndex, lookForOtherJobs, canSleep, gainRestAndHealth);
            return Toils_LayDown.LayDown(bedIndex, hasBed, lookForOtherJobs, canSleep, gainRestAndHealth, noBedLayingPosture, deathrest);
        }
    }
    //After RJW's bed sex queue management.
    [HarmonyPatch]
    public static class RJW_JobDriver_SexBaseRecieverLoved_MakeNewToils_Patch
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(JobDriver_SexBaseRecieverLoved), "MakeNewToils"));
        }
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var keepLyingDown = AccessTools.Method(typeof(JobInBedUtility), nameof(JobInBedUtility.KeepLyingDown));
            var keepLyingDownOrJoin = AccessTools.Method(typeof(RJW_JobDriver_SexBaseRecieverLoved_MakeNewToils_Patch), nameof(KeepLyingDownOrJoin));
            bool patched = false;
            foreach (var code in instructions)
            {
                if (!patched && code.Calls(keepLyingDown))
                {
                    code.operand = keepLyingDownOrJoin; //same arguments (driver, bedIndex)
                    patched = true;
                }
                yield return code;
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] RJW JobDriver_SexBaseRecieverLoved.MakeNewToils: no KeepLyingDown call found. Patch had no effect.");
        }
        public static void KeepLyingDownOrJoin(JobDriver_Sex driver, TargetIndex bedIndex)
        {
            if (driver.job.GetTarget(bedIndex).Thing is Building_Bed bed && !bed.IsOwner(driver.pawn) && RPR_BedJoiningUtility.PartnerOwnsBed(bed, driver.pawn))
                driver.KeepLyingDownAsJoiner(bedIndex);
            else
                driver.KeepLyingDown(bedIndex);
        }
        public static void KeepLyingDownAsJoiner(this JobDriver driver, TargetIndex bedIndex)
        {
            driver.AddFinishAction(delegate (JobCondition condition)
            {
                Pawn pawn = driver.pawn;
                if (condition == JobCondition.Succeeded && !pawn.Drafted)
                {
                    pawn.jobs.jobQueue.EnqueueFirst(JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, pawn.CurJob.GetTarget(bedIndex)));
                }
            });
        }
    }
}
