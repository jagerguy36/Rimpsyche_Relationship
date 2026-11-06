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
            if (pawn.compPsyche()?.Enabled != true || partner.compPsyche()?.Enabled != true) return;
            //Each pawn's driver calls this, so each handles its own side.
            RPR_Utility.ApplyCheating(pawn, partner);
            //The Lovebuddy chance is rolled by the lead.
            if (pawn.jobs.curDriver is JobDriver_SexLead && Rand.Chance(RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(pawn, partner)))
                RPR_Utility.MakeLoveBuddies(pawn, partner);
        }
    }
}
