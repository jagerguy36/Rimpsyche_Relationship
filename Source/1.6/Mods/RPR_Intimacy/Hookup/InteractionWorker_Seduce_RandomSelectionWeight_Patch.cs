using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(InteractionWorker_Seduce), nameof(InteractionWorker_Seduce.RandomSelectionWeight))]
    public static class InteractionWorker_Seduce_RandomSelectionWeight_Patch
    {
        public static bool Prefix(ref float __result, Pawn initiator, Pawn recipient)
        {
            if (initiator.compPsyche()?.IsBusy == true || recipient.compPsyche()?.IsBusy == true)
            {
                __result = 0f;
                return false;
            }
            if (!RimpsycheRelationshipSettings.RPR_Intimacy_IntegrateSelection) return true;
            //Pairs our flirt/Show Affection covers skip Intimacy seduce
            if (initiator.compPsyche()?.Enabled != true || recipient.compPsyche()?.Enabled != true) return true;
            __result = 0f;
            return false;
        }
    }
}
