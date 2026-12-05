using HarmonyLib;
using LoveyDoveySexWithEuterpe;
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
            pawnPsyche.Relationship.Notify_LovinWith(partner);
            if (!pawnPsyche.Enabled) return;
            pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
            //The Lovebuddy chance is rolled by the lead.
            if (pawn.jobs.curDriver is JobDriver_SexLead && Rand.Chance(RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(pawn, partner)))
                RPR_Utility.MakeLoveBuddies(pawn, partner);
        }
    }
}
