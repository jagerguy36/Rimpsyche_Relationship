using HarmonyLib;
using RimWorld;
using rjw;
using rjw.Modules.Attraction;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.NeedyForHookup))]
    public static class RPR_LovinUtility_NeedyForHookup_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn)
        {
            __result = xxx.is_hornyorfrustrated(pawn); // from ThinkNode_ConditionalHornyOrFrustrated
            return false;
        }
    }

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.GetSexNeed))]
    public static class RPR_LovinUtility_GetSexNeed_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            if (pawn.needs.TryGetNeed<Need_Sex>(out var needSex))
            {
                __result = needSex.CurLevel;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.SteamyNeedFactor))]
    public static class RPR_LovinUtility_SteamyNeedFactor_Patch
    {
        public static bool Prefix(ref float __result, Pawn pawn)
        {
            if (pawn.needs.TryGetNeed<Need_Sex>(out var needSex))
            {
                __result = 1f + 0.2f * (0.5f - needSex.CurLevel); // 0.9 (satisfied) ~ [1 at 0.5] ~ 1.1 (needy).
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.CanHookupNow))]
    public static class RPR_LovinUtility_CanHookupNow_Patch
    {
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner)
        {
            __result = RJW_CanHookupNow(pawn, partner);
            return false;
        }
        public static bool RJW_CanHookupNow(Pawn pawn, Pawn partner)
        {
            // RJW's casual hookup switches for single pawns.
            bool switchesBlock = !RJWHookupSettings.HookupsEnabled || !RJWHookupSettings.QuickHookupsEnabled || (pawn.IsFreeColonist && !RJWHookupSettings.ColonistsCanHookup && !RJWSettings.WildMode);
            if (switchesBlock && !LovePartnerRelationUtility.LovePartnerRelationExists(pawn, partner)) return false;
            if (!pawn.HasParts()) return false; // For some reason RJW only checks this for the initiator.
            //if (!SexUtility.ReadyForHookup(pawn)) return false; // 1. checks the timetable, if it is work time follow the mod setting. 2 stops excessive scan in RJW. >> Not needed here because our scehdule check does not allow work time anyway and our approach is based on interaction.
            if (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)) return false; // canLovinTick check with Need Overriding
            if (!CasualSex_Helper.CanTargetHookup(pawn, partner)) return false; // Checks RJW settings. Also does the same thing as above for the partner
            if (!CasualSex_Helper.CanHaveSex(pawn) || !CasualSex_Helper.CanHaveSex(partner)) return false; // check for parts. Does can_do_loving(Race and Age Check) internally
            if (!pawn.health.capacities.CanBeAwake || !partner.health.capacities.CanBeAwake) return false; // JoinInBed does not go through CanDoActivitiesNow (and its PawnHealthyEnough that checks PawnHealthState.Mobile), so we check it here.
            if (pawn.needs?.food?.Starving == true || partner.needs?.food?.Starving == true) return false;
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            if (!RPR_LovinUtility.IdeoAllowsLovin(pawn, partner)) return false; // Not an RJW check, added for consistency.
            return true;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.InitiatorWillingForSteamy))]
    public static class RPR_LovinUtility_InitiatorWillingForSteamy_Patch
    {
        public static void Postfix(ref bool __result, Pawn initiator, Pawn recipient)
        {
            if (!__result) return;
            CasualSex_Helper.GetCasualHookupSettingsForPawn(initiator, out float minFuckability, out int minRelationship, out float minAttractiveness);
            __result = AttractionUtility.Evaluate(initiator, recipient, AttractionPurpose.ForFucking) >= minFuckability
                && initiator.relations.OpinionOf(recipient) >= minRelationship
                && initiator.relations.SecondaryRomanceChanceFactor(recipient) >= minAttractiveness;
        }
    }
    [HarmonyPatch(typeof(RPR_LovinUtility), nameof(RPR_LovinUtility.RecipientWillingForSteamy))]
    public static class RPR_LovinUtility_RecipientWillingForSteamy_Patch
    {
        public static void Postfix(ref bool __result, Pawn initiator, Pawn recipient)
        {
            if (!__result) return;
            CasualSex_Helper.GetCasualHookupSettingsForPawn(recipient, out float minFuckability, out int minRelationship, out float minAttractiveness);
            __result = AttractionUtility.Evaluate(recipient, initiator, AttractionPurpose.ForFucking) >= minFuckability
                && recipient.relations.OpinionOf(initiator) >= minRelationship
                && recipient.relations.SecondaryRomanceChanceFactor(initiator) >= minAttractiveness;
        }
    }
}
