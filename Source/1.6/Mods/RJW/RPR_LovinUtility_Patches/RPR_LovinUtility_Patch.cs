using HarmonyLib;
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
        public static bool Prefix(ref bool __result, Pawn pawn, Pawn partner, bool joinInBed)
        {
            __result = RJW_CanHookupNow(pawn, partner, joinInBed);
            return false;
        }
        public static bool RJW_CanHookupNow(Pawn pawn, Pawn partner, bool joinInBed)
        {
            if (!joinInBed)
            {
                // RJW's hookup switches
                if (!RJWHookupSettings.HookupsEnabled) return false;
                if (!RJWHookupSettings.QuickHookupsEnabled) return false; // Our hookups are RJW quickies.
                if (pawn.IsFreeColonist && !RJWHookupSettings.ColonistsCanHookup && !RJWSettings.WildMode) return false;
                if (!CasualSex_Helper.CanTargetHookup(pawn, partner)) return false;
            }
            else
            {
                //Join in bed lovin which is considered vanilla lovin
                if (!SexUtility.ReadyForLovin(partner) && !xxx.is_hornyorfrustrated(partner)) return false; // CanTargetHookup without hookup check (join in bed is considered bed lovin, not hookup)
                if (!pawn.health.capacities.CanBeAwake || !partner.health.capacities.CanBeAwake) return false; // JoinInBed does not go through CanDoActivitiesNow (and its PawnHealthyEnough that checks PawnHealthState.Mobile), so we check it here.
            }
            if (!pawn.HasParts()) return false; // For some reason RJW only checks this for the initiator.
            //if (!SexUtility.ReadyForHookup(pawn)) return false; // 1. checks the timetable, if it is work time follow the mod setting. 2 stops excessive scan in RJW. >> Not needed here because our scehdule check does not allow work time anyway and our approach is based on interaction.
            if (!SexUtility.ReadyForLovin(pawn) && !xxx.is_frustrated(pawn)) return false; // Initiator side check per rjw rule. canLovinTick check with Need Overriding
            if (!CasualSex_Helper.CanHaveSex(pawn) || !CasualSex_Helper.CanHaveSex(partner)) return false; // check for parts. Does can_do_loving(Race and Age Check) internally
            if (pawn.needs?.food?.Starving == true || partner.needs?.food?.Starving == true) return false;
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            if (!RPR_LovinUtility.IdeoAllowsLovin(pawn, partner)) return false; // Not an RJW check, added for consistency.
            // RJW's check, run for all lovin except vanilla lovin (even when override is on).
            if (!joinInBed)
            {
                if (!AttractionUtility.IsGenderOk(pawn, partner) || !AttractionUtility.IsGenderOk(partner, pawn)) return false; // RJW's gender settings
                if (!AttractionUtility.IsAgeOk(pawn, partner)) return false; // a youth and an adult only as love partners
                if (!xxx.is_healthy_enough(pawn) && !xxx.is_psychopath(pawn)) return false;
                if (!xxx.is_healthy_enough(partner) && !xxx.is_psychopath(partner)) return false;
                if (!xxx.is_not_dying(partner) && !xxx.is_psychopath(pawn) && !xxx.is_rapist(pawn) && !xxx.is_bloodlust(pawn)) return false;
                if (!xxx.is_not_dying(pawn) && !xxx.is_psychopath(partner) && !xxx.is_rapist(partner) && !xxx.is_bloodlust(partner)) return false;
            }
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
