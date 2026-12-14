using HarmonyLib;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_Breakup), nameof(InteractionWorker_Breakup.Interacted))]
    public static class InteractionWorker_Breakup_Interacted_Patch
    {
        // Vanilla only removes Lover and Fiance before adding ExLover. Remove the Lovefriend relation first so the rest of vanilla's breakup applies to Lovefriends too.
        public static void Prefix(Pawn initiator, Pawn recipient)
        {
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
        }
    }
}
