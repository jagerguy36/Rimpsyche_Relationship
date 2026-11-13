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
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled != true) return;
            RPR_Utility.ApplyCheating(pawn, partner);
            if (partner.compPsyche()?.Enabled != true) return;
            pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
            pawnPsyche.Relationship.RegisterRomanceInteraction(partner);
            //The Lovebuddy chance is rolled by the lead.
            if (pawn.jobs.curDriver is JobDriver_SexLead && Rand.Chance(RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(pawn, partner)))
                RPR_Utility.MakeLoveBuddies(pawn, partner);
        }
    }
}
