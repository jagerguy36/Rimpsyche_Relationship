using BetterRomance;
using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.CanHookupNow))]
    public static class RPR_LovinUtility_CanHookupNow_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn, Pawn partner)
        {
            if (!__result) return;
            __result = !pawn.SexRepulsed(partner) && !partner.SexRepulsed(pawn);
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.NeedyForHookup))]
    public static class RPR_LovinUtility_NeedyForHookup_Patch
    {
        public static void Postfix(ref bool __result, Pawn pawn)
        {
            if (!__result) return;
            __result = !pawn.IsAsexual();
        }
    }
    [HarmonyPatch(typeof(RPR_InteractionWorker_ShowAffection), nameof(RPR_InteractionWorker_ShowAffection.HookupUrgency))]
    public static class RPR_InteractionWorker_ShowAffection_HookupUrgency_Patch
    {
        public static void Postfix(ref float __result, Pawn pawn)
        {
            if (__result <= 0f) return;
            if (pawn.IsAsexual()) __result = 0f;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.InitiatorWillingForSteamy))]
    public static class RPR_LovinUtility_InitiatorWillingForSteamy_Patch
    {
        public static void Postfix(ref bool __result, Pawn initiator)
        {
            if (!__result) return;
            __result = !initiator.IsAsexual();
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.RecipientWillingForSteamy))]
    public static class RPR_LovinUtility_RecipientWillingForSteamy_Patch
    {
        public static void Postfix(ref bool __result, Pawn initiator, Pawn recipient)
        {
            if (!__result) return;
            if (recipient.SexRepulsed())
            {
                __result = false;
                return;
            }
            //WBR's SexAverse Code
            if (recipient.IsAsexual() && recipient.AsexualRating() < 0.5f)
            {
                List<DirectPawnRelation> relations = recipient.relations.DirectRelations;
                for (int i = 0; i < relations.Count; i++)
                {
                    if (relations[i].otherPawn == initiator && RelationshipDatabase.ConsummatedRelationsHash.Contains(relations[i].def)) return;
                }
                __result = false;
            }
        }
    }
}
