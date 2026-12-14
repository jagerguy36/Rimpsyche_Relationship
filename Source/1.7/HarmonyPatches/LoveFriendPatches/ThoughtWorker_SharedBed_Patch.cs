using HarmonyLib;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(ThoughtWorker_SharedBed), "CurrentStateInternal")]
    public class ThoughtWorker_SharedBed_Patch
    {
        public static bool Prefix(ThoughtWorker_SharedBed __instance, Pawn p, ref ThoughtState __result)
        {
            __result = false;
            if (!p.RaceProps.Humanlike)
            {
                return false;
            }
            var other = LovePartnerRelationUtility.GetMostDislikedNonPartnerBedOwner(p);
            if (other != null)
            {
                var compPsyche = p.compPsyche();
                if(compPsyche?.TryGetRomanticRelationDef(other, out var relationDef) == true && relationDef == DefOfRPR.RPR_Lovefriend)
                {
                    __result = ThoughtState.ActiveAtStage(1);
                }
                else
                {
                    __result = ThoughtState.ActiveAtStage(0);
                }
            }
            return false;
        }
    }

    [HarmonyPatch(typeof(Thought_SharedBed), "BaseMoodOffset", MethodType.Getter)]
    public static class Thought_SharedBed_BaseMoodOffset_Patch
    {
        public static void Postfix(Thought_SharedBed __instance, ref float __result)
        {
            if (__instance.CurStageIndex == 1) __result -= 5f;
        }
    }
}