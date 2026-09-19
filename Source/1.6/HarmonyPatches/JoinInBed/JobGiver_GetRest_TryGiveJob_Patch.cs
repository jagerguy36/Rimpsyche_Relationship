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
                DirectPawnRelation directPawnRelation = RPR_LovinUtilitiy.ExistingMostLikedJoinBedRel(pawn, allowDead: false);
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
            if (RPR_LovinUtilitiy.WantsAndCanDoLovin(pawn, partner) && RPR_LovinUtilitiy.CanUseRomanceParterBedNow(bed, pawn))
            {
                return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, bed, partner);
            }
            return null;
        }
    }
}
