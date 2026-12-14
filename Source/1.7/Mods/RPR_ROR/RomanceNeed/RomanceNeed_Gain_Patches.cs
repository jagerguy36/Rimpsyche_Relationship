using HarmonyLib;
using RomanceOnTheRim;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //ROP values
    //joy together 0.35
    //common kiss 0.25
    //vanilla lovin 0.5.

    //Each pawn's driver adds its own side.
    //Romantic dates only.
    [HarmonyPatch(typeof(RPR_HangoutDriver), nameof(RPR_HangoutDriver.HangoutTimeSpent))]
    public static class RPR_HangoutDriver_HangoutTimeSpent_Patch
    {
        public static void Postfix(Pawn pawn, Pawn partner, float share, HangoutKind hangoutKind)
        {
            if (hangoutKind != HangoutKind.Date || !RPR_Utility.LovePartnerRelationExists(pawn, partner)) return;
            pawn.TryAffectRomanceNeedLevel(0.35f * share);
        }
    }

    //Show Affection only happens between love partners.
    [HarmonyPatch(typeof(RPR_InteractionWorker_ShowAffection), "ShowAffection")]
    public static class RPR_InteractionWorker_ShowAffection_ShowAffection_Patch
    {
        public static void Postfix(Pawn initiator, Pawn recipient, bool positive)
        {
            if (!positive) return;
            initiator.TryAffectRomanceNeedLevel(0.25f);
            recipient.TryAffectRomanceNeedLevel(0.25f);
        }
    }

    //Each pawn's driver adds its own side. Covers hookups and JoinInBed lovin.
    [HarmonyPatch(typeof(RPR_Hookup_SexBase), nameof(RPR_Hookup_SexBase.GiveMemory))]
    public static class RPR_Hookup_SexBase_GiveMemory_Patch
    {
        public static void Postfix(Pawn pawn, Pawn partner)
        {
            if (!RPR_Utility.LovePartnerRelationExists(pawn, partner)) return;
            pawn.TryAffectRomanceNeedLevel(0.5f);
        }
    }

    //Half of lovin.
    [HarmonyPatch(typeof(RPR_Hookup_Necking), nameof(RPR_Hookup_Necking.GiveMemory))]
    public static class RPR_Hookup_Necking_GiveMemory_Patch
    {
        public static void Postfix(Pawn pawn, Pawn partner)
        {
            if (!RPR_Utility.LovePartnerRelationExists(pawn, partner)) return;
            pawn.TryAffectRomanceNeedLevel(0.25f);
        }
    }
}
