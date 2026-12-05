using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [HarmonyPatch(typeof(SexUtilities), nameof(SexUtilities.ApplyLovinThoughts))]
    public static class SexUtilities_ApplyLovinThoughts_Patch
    {
        public static void Postfix(Pawn pawn, Pawn partner)
        {
            //Each pawn's driver calls this, so each handles its own side.
            RPR_Utility.ApplyCheating(pawn, partner);
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche == null) return;
            pawnPsyche.Relationship.RegisterRomanceInteraction(partner);
            if (pawnPsyche.Enabled) pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
            //The lead promotes (checks both psyches itself). Intimacy tries the psychic bond after this; a bond promotes them itself.
            if (pawn.jobs.curDriver is JobDriver_SexLead && !InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, partner))
                RPR_Utility.PromoteAfterHookup(pawn, partner);
            //Promotion reads the previous lovin, so record this one after.
            pawnPsyche.Relationship.Notify_LovinWith(partner);

        }
    }
}
