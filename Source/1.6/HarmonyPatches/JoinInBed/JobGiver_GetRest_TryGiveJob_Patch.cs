using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(JobGiver_GetRest), "TryGiveJob")]
    public static class JobGiver_GetRest_TryGiveJob_Patch
    {
        public static bool Prefix(JobGiver_GetRest __instance, Pawn pawn, ref Job __result)
        {
            if (pawn.Faction != Faction.OfPlayer) return true;
            __result = null;
            Need_Rest rest = pawn.needs.rest;
            if (rest == null || (int)rest.CurCategory < (int)__instance.minCategory || rest.CurLevelPercentage > __instance.maxLevelPercentage) return false;
            if (RestUtility.DisturbancePreventsLyingDown(pawn)) return false;
            Lord lord = pawn.GetLord();
            if ((lord == null || lord.CurLordToil == null || lord.CurLordToil.AllowRestingInBed) && !pawn.IsWildMan() && (!pawn.InMentalState || pawn.MentalState.AllowRestingInBed))
            {
                //TODO: will confer the condition check to ExistingMostLikedJoinBedRel function 
                DirectPawnRelation directPawnRelation = RPR_LovinUtility.ExistingMostLikedJoinBedRel(pawn);
                if (directPawnRelation != null && directPawnRelation.def == DefOfRPR.RPR_Lovefriend)
                {
                    Pawn partner = directPawnRelation.otherPawn;
                    if (partner?.Faction == Faction.OfPlayer)
                    {
                        Building_Bed partnerCurrentBed = partner.CurrentBed();
                        if (partnerCurrentBed != null && !partnerCurrentBed.Medical && partner.InBed() && !partnerCurrentBed.IsOwner(pawn) && (partnerCurrentBed.AnyUnownedSleepingSlot || pawn.CurrentBed() == partnerCurrentBed))
                        {
                            var job = TryGiveJoinInBedJob(partnerCurrentBed, pawn, partner);
                            if (job != null)
                            {
                                __result = job;
                                return false;
                            }
                        }
                    }
                }
            }
            return true;
        }
        public static Job TryGiveJoinInBedJob(Building_Bed bed, Pawn pawn, Pawn partner)
        {
            if (RPR_LovinUtility.WantsAndCanDoLovin(pawn, partner) && RPR_LovinUtility.CanUseRomanceParterBedNow(bed, pawn))
            {
                return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, partner, bed);
            }
            return null;
        }
    }
}
