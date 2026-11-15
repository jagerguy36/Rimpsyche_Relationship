using HarmonyLib;
using RimWorld;
using UnityEngine;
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
            var psyche = pawn.compPsyche();
            if (psyche?.Enabled != true) return true;
            if (psyche.LoversCache.Count == 0) return true;
            if (pawn.CurJob?.def == DefOfRPR.RPR_JoinInBed)
            {
                //__result = pawn.CurJob;
                __result = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, pawn.CurJob.targetA);
                return false;
            }
            if (pawn.InBed()) return true;
            __result = null;
            Need_Rest rest = pawn.needs.rest;
            if (rest == null || (int)rest.CurCategory < (int)__instance.minCategory || rest.CurLevelPercentage > __instance.maxLevelPercentage) return false;
            if (RestUtility.DisturbancePreventsLyingDown(pawn)) return false;
            Lord lord = pawn.GetLord();
            if ((lord == null || lord.CurLordToil == null || lord.CurLordToil.AllowRestingInBed) && !pawn.IsWildMan() && (!pawn.InMentalState || pawn.MentalState.AllowRestingInBed))
            {
                DirectPawnRelation directPawnRelation = RPR_LovinUtility.ChooseJoinBedPartner(pawn, out Building_Bed joinBed, out bool sleepOnly); //Checks joinability and willingness
                if (directPawnRelation != null)
                {
                    if (sleepOnly)
                    {
                        __result = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, joinBed); //Just join in bed
                        return false;
                    }
                    Pawn partner = directPawnRelation.otherPawn;
                    var job = TryGiveJoinInBedJob(joinBed, pawn, partner);
                    if (job != null)
                    {
                        __result = job;
                        return false;
                    }
                }
            }
            return true;
        }
        public static Job TryGiveJoinInBedJob(Building_Bed bed, Pawn pawn, Pawn partner)
        {
            if (Rand.Chance(Mathf.Clamp01(RPR_LovinUtility.JoinInBedReceptiveFactor(partner))))
            {
                return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, partner, bed);
            }
            return null;
        }
    }
}
