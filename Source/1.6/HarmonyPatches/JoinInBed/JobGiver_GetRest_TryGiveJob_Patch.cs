using HarmonyLib;
using RimWorld;
using System;
using System.Reflection;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(JobGiver_GetRest), "TryGiveJob")]
    public static class JobGiver_GetRest_TryGiveJob_Patch
    {
        public static bool Prefix(Pawn pawn, ref Job __result)
        {
            if (pawn.Faction == Faction.OfPlayer)
            {
                Log.Message("in faction");
                DirectPawnRelation directPawnRelation = RelationUtility.ExistingMostLikedJoinBedRel(pawn, allowDead: false);
                if (directPawnRelation != null && directPawnRelation.def == DefOfRPR.RPR_Lovefriend)
                {
                    Log.Message("1");
                    Pawn partner = directPawnRelation.otherPawn;
                    if (partner?.Faction == Faction.OfPlayer)
                    {
                        Log.Message("2");
                        Building_Bed partnerCurrentBed = partner.CurrentBed();
                        if (partnerCurrentBed != null && !partnerCurrentBed.Medical && partner.InBed() && !partnerCurrentBed.IsOwner(pawn) && partnerCurrentBed.AnyUnownedSleepingSlot && WantsAndCanDoLovin(pawn, partner) && JobDriver_RPR_JoinInBed.CanUseRomanceParterBedNow(partnerCurrentBed, pawn))
                        {
                            Log.Message("true");
                            __result = JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, partnerCurrentBed, partner);
                            return false;
                        }
                    }
                }
            }
            return true;
        }
        private static bool WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            Log.Message("WantsAndCanDoLovin");
            if (Find.TickManager.TicksGame < pawn.mindState.canLovinTick || Find.TickManager.TicksGame < partner.mindState.canLovinTick) return false;
            if (!partner.health.capacities.CanBeAwake) return false;
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            //if pawn lovin need is not low enough return false;
            return true;
        }
    }
}
