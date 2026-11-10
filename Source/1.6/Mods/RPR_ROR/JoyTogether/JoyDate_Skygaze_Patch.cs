using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using System.Linq;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //Lovers' skygaze goes through ROR's couple skygaze. Everyone else keeps RPR.
    [HarmonyPatch(typeof(RPR_JoyDate_HangoutWorker), "TryGiveTwoJobsSkygaze")]
    public static class RPR_JoyDate_HangoutWorker_TryGiveTwoJobsSkygaze_Patch
    {
        public static bool Prefix(ref (Job, Job) __result, Pawn a, Pawn b)
        {
            if (RomanticInteractionDefOf.RomanceOnTheRim_Interaction_SkygazeTogether.Worker.SelectionWeight <= 0f) return true;
            bool rorCoversPair = (a.HasActiveRomanceNeed(out Need_Romance needA) && needA.CachedLoversColonist.Contains(b))
                              || (b.HasActiveRomanceNeed(out Need_Romance needB) && needB.CachedLoversColonist.Contains(a));
            if (!rorCoversPair) return true;
            __result = (null, null);
            return false;
        }
    }
}
