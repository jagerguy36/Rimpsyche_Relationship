using HarmonyLib;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_Breakup), nameof(InteractionWorker_Breakup.RandomSelectionWeight))]
    public static class InteractionWorker_Breakup_RandomSelectionWeight_Patch
    {
        public static bool Prefix(Pawn initiator, Pawn recipient, float __result)
        {
            if (initiator.relations.DirectRelationExists(DefOfRPR.RPR_Lovefriend, recipient))
            {
                __result = 0f;
                return false;
            }
            return true;
        }
    }
}
