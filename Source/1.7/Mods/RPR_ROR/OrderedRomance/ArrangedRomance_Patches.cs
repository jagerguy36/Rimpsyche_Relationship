using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.ROR
{
    [HarmonyPatch(typeof(RelationsUtility), "GiveRomanceJob")]
    public static class RelationsUtility_GiveRomanceJob_Patch
    {
        public static bool Prefix(Pawn romancer, Pawn romanceTarget)
        {
            if (romancer.Ideo?.HasPrecept(CustomPreceptDefOf.RomanceOnTheRim_RomanceAttempt_Arranged) != true) return true; //Patched to do flirt instead
            Job job = JobMaker.MakeJob(JobDefOf.TryRomance, romanceTarget);
            job.interaction = InteractionDefOf.RomanceAttempt;
            romancer.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            return false;
        }
    }

    [HarmonyPatch(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.OrderedFlirtChance))]
    public static class RPR_FlirtUtility_OrderedFlirtChance_Patch
    {
        public static bool Prefix(ref float __result, Pawn initiator, Pawn recipient)
        {
            if (initiator.Ideo?.HasPrecept(CustomPreceptDefOf.RomanceOnTheRim_RomanceAttempt_Arranged) != true) return true;
            __result = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient);
            return false;
        }
    }
}
