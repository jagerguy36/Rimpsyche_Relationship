using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_HookupUtility
    {
        private static readonly HashSet<ThingDef> allbedDefs;
        static RPR_HookupUtility()
        {
            allbedDefs = (from d in DefDatabase<ThingDef>.AllDefs
                          where (
                          d.IsBed &&
                          d.building.bed_humanlike &&
                          d.building.bed_maxBodySize >= LifeStageDefOf.HumanlikeChild.bodySizeFactor &&
                          d != ThingDefOf.DeathrestCasket)
                          select d).ToHashSet();
        }

        private const int sightDistance = 13; //Interaction HorDistance is 6, witnessed distance is 12, flee all pawn flee distance is 23
        private const int runDistanceMax = 40; //How far the pawn will move
        private const float runDistanceMaxFloat = 40f; //How far the pawn will move
        private const int runDistanceSquared = runDistanceMax * runDistanceMax;
        private const int maxDistSquared = (sightDistance + runDistanceMax) * (sightDistance + runDistanceMax);
        private const int sightDistSquared = sightDistance * sightDistance;
        private static readonly HashSet<int> tmpInvIds = [];
        public static IntVec3 FindHookupLocation(Pawn pawn, Pawn partner, out Building_Bed bed, out int pawnSpot, out int partnerSpot)
        {
            Map map = pawn.Map;
            bed = null;
            pawnSpot = -1;
            partnerSpot = -1;
            int tempPawnSpot = -1;
            int tempPartnerSpot = -1;
            IntVec3 position = pawn.Position;
            IntVec3 bestCell = IntVec3.Invalid;
            FloatRange temperatureA = pawn.ComfortableTemperatureRange();
            FloatRange temperatureB = partner.ComfortableTemperatureRange();
            List<Pawn> all_pawns = ScanPotentialObservers(pawn, partner, maxDistSquared);

            // Find best candidate
            var pawnBed = pawn.ownership.OwnedBed;
            var partnerBed = partner.ownership.OwnedBed;
            int pawnBedSpot = 0;
            int partnerBedSpot = 0;
            if (pawnBed?.Map == map)
            {
                IntVec3 bedPosition = pawnBed.Position;
                float distToBed = (pawn.Position - bedPosition).LengthHorizontalSquared;
                if (distToBed <= runDistanceSquared
                    && !pawnBed.IsForbidden(pawn) && !pawnBed.IsForbidden(partner)
                    && CanBothReach(bedPosition, pawn, partner)
                    && !MightBeSeen(all_pawns, bedPosition, pawn, sightDistSquared))
                {
                    pawnBedSpot = AvailableSpots(pawnBed, pawn, partner, out tempPawnSpot, out tempPartnerSpot);
                    if (pawnBedSpot == 2)
                    {
                        bed = pawnBed;
                        pawnSpot = tempPawnSpot;
                        partnerSpot = tempPartnerSpot;
                        return bedPosition;
                    }
                }
            }
            if (partnerBed?.Map == map)
            {
                IntVec3 bedPosition = partnerBed.Position;
                float distToBed = (pawn.Position - bedPosition).LengthHorizontalSquared;
                if (distToBed <= runDistanceSquared
                    && !partnerBed.IsForbidden(pawn) && !partnerBed.IsForbidden(partner)
                    && CanBothReach(bedPosition, pawn, partner)
                    && !MightBeSeen(all_pawns, bedPosition, pawn, sightDistSquared))
                {
                    partnerBedSpot = AvailableSpots(partnerBed, pawn, partner, out tempPawnSpot, out tempPartnerSpot);
                    if (partnerBedSpot == 2)
                    {
                        bed = partnerBed;
                        pawnSpot = tempPawnSpot;
                        partnerSpot = tempPartnerSpot;
                        return bedPosition;
                    }
                }
            }
            if (pawnBedSpot > 0)
            {
                bed = null;
                pawnSpot = -1;
                partnerSpot = -1;
                return pawnBed.Position;
            }
            else if (partnerBedSpot > 0)
            {
                bed = null;
                pawnSpot = -1;
                partnerSpot = -1;
                return partnerBed.Position;
            }
            //Unowned Bed
            int commonBedSpot = 0;
            var tempBed = (Building_Bed)GenClosest.ClosestThingReachable(position, map, ThingRequest.ForGroup(ThingRequestGroup.Bed), PathEndMode.OnCell, TraverseParms.For(pawn), runDistanceMaxFloat,
                b =>
                {
                    if (b is not Building_Bed commonBed)
                        return false;
                    if (!allbedDefs.Contains(commonBed.def) || !commonBed.ForColonists || commonBed.Medical)
                        return false;
                    if (commonBed.OwnersForReading.Any(o => o != pawn && o != partner))
                        return false;
                    if (commonBed.IsForbidden(pawn) || commonBed.IsForbidden(partner)) return false;
                    if (!CanBothReach(commonBed.Position, pawn, partner) || MightBeSeen(all_pawns, commonBed.Position, pawn, sightDistSquared))
                        return false;
                    commonBedSpot = AvailableSpots(commonBed, pawn, partner, out tempPawnSpot, out tempPartnerSpot);
                    if (commonBedSpot > 0)
                    {
                        return true;
                    }
                    return false;
                });

            if (tempBed != null)
            {
                commonBedSpot = AvailableSpots(tempBed, pawn, partner, out tempPawnSpot, out tempPartnerSpot); //The search may have tested other beds after this one.
                if (commonBedSpot == 2)
                {
                    bed = tempBed;
                    pawnSpot = tempPawnSpot;
                    partnerSpot = tempPartnerSpot;
                    return bed.Position;
                }
                else if (commonBedSpot == 1)
                {
                    bed = null;
                    pawnSpot = -1;
                    partnerSpot = -1;
                    return tempBed.Position;
                }
            }
            //Spots
            List<Region> regions = new();
            RegionTraverser.BreadthFirstTraverse(position.GetRegion(map), (from, region) =>
                region.Allows(TraverseParms.For(pawn), isDestination: true) &&
                region.Allows(TraverseParms.For(partner), isDestination: true) &&
                region.extentsClose.ClosestDistSquaredTo(position) <= runDistanceSquared,
                region => {
                    regions.Add(region);
                    return false;
                }
            );
            float bestScore = -200f;
            for (int i = 0; i < 20; i++)
            {
                Region region = regions.RandomElementByWeight(r => r.CellCount);
                if (!region.TryFindRandomCellInRegion(c => (c - position).LengthHorizontalSquared <= runDistanceSquared, out IntVec3 candidate))
                    continue;
                if (!candidate.Standable(map)) continue;
                if (candidate.IsForbidden(pawn) || candidate.IsForbidden(partner)) continue;
                if (!map.pawnDestinationReservationManager.CanReserve(candidate, pawn)) continue;
                var pawnDanger = candidate.GetDangerFor(pawn, map);
                var partnerDanger = candidate.GetDangerFor(partner, map);
                if (pawnDanger == Danger.Deadly || partnerDanger == Danger.Deadly) continue;
                if (candidate.ContainsTrap(map)) continue;
                if (candidate.ContainsStaticFire(map)) continue;
                var candidateTerrain = candidate.GetTerrain(map);
                if (candidateTerrain.dangerous) continue;
                bool might_be_seen = MightBeSeen(all_pawns, candidate, pawn, sightDistSquared);
                if (might_be_seen) continue;

                float score = 0;
                float distanceRatioSquared = (candidate - position).LengthHorizontalSquared / (float)runDistanceSquared;
                score += (1f - distanceRatioSquared) * 15f;
                var candTemp = candidate.GetTemperature(map);
                if (candTemp > temperatureA.min && candTemp < temperatureA.max && candTemp > temperatureB.min && candTemp < temperatureB.max)
                    score += 20f;
                else
                    score -= 25f;
                if (pawnDanger == Danger.Some || partnerDanger == Danger.Some)
                    score -= 30f;
                else if (pawnDanger == Danger.None && partnerDanger == Danger.None)
                    score += 5f;
                if (candidateTerrain == TerrainDefOf.WaterShallow ||
                    candidateTerrain == TerrainDefOf.WaterMovingShallow ||
                    candidateTerrain == TerrainDefOf.WaterOceanShallow)
                    score -= 25f;
                Room room = candidate.GetRoom(map);
                bool ownedByPawn = false;
                bool hasOwner = false;
                foreach (Pawn owner in room.Owners)
                {
                    hasOwner = true;
                    if (owner == pawn || owner == partner)
                    {
                        ownedByPawn = true;
                        break;
                    }
                }
                if (!hasOwner)
                    score += 10f;
                else if (ownedByPawn)
                    score += 70f;
                if (room.IsDoorway)
                    score -= 50f;
                if (room.Role == RoomRoleDefOf.Bedroom)
                    score += 10f;
                if (score > bestScore && pawn.CanReach(candidate, PathEndMode.OnCell, Danger.Some) && partner.CanReach(candidate, PathEndMode.OnCell, Danger.Some))
                {
                    bestScore = score;
                    bestCell = candidate;
                    if (score >= 57.15f) //base 35, bedroom 10, within 5 tile +12.15. This means if there is some safe bedroom within 5 tiles, we'll take that.
                    {
                        return bestCell;
                    }
                }
            }
            return bestCell;
        }
        public static int AvailableSpots(Building_Bed bed, Pawn pawn, Pawn partner, out int pawnSpot, out int partnerSpot) //0 or 1 or 2
        {
            bed.IsOwner(pawn, out int? pawnSlot);
            bed.IsOwner(partner, out int? partnerSlot);
            pawnSpot = pawnSlot ?? -1;
            partnerSpot = partnerSlot ?? -1;
            if (bed.Map.reservationManager.ReservationsReadOnly.Any(r => r.Target == bed && r.Claimant != pawn && r.Claimant != partner))
            {
                return 0; } //Someone else is on their way to this bed
            for (int i = 0; i < bed.SleepingSlotsCount; i++)
            {
                if (bed.GetCurOccupant(i) != null) return 0;
                if (i == pawnSpot || i == partnerSpot) continue;
                if (i < bed.OwnersForReading.Count) continue; //Owner i sleeps on side i, so this side belongs to someone else
                if (pawnSpot == -1) pawnSpot = i;
                else if (partnerSpot == -1) partnerSpot = i;
            }
            if (pawnSpot != -1 && partnerSpot != -1) return 2;
            return bed.SleepingSlotsCount == 1 ? 1 : 0;
        }
        public static bool CanBothReach(IntVec3 position, Pawn pawn, Pawn partner)
        {
            return (pawn.CanReach(position, PathEndMode.OnCell, Danger.Some) && partner.CanReach(position, PathEndMode.OnCell, Danger.Some));
        }
        public static List<Pawn> ScanPotentialObservers(Pawn pawn, Pawn partner, int distSquared = sightDistSquared) //For finding suitable hiding location
        {
            List<Pawn> all_pawns = new();
            tmpInvIds.Clear();
            tmpInvIds.Add(pawn.thingIDNumber);
            tmpInvIds.Add(partner.thingIDNumber);
            Region region = pawn.GetRegion();
            if (region == null)
            {
                return all_pawns;
            }
            var pawnPos = pawn.Position;
            RegionTraverser.BreadthFirstTraverse(region, (Region from, Region to) => (to.extentsClose.ClosestDistSquaredTo(pawnPos) <= distSquared), delegate (Region reg)
            {
                List<Thing> list = reg.ListerThings.ThingsInGroup(ThingRequestGroup.Pawn);
                for (int i = 0; i < list.Count; i++)
                {
                    if (tmpInvIds.Add(list[i].thingIDNumber)
                        && list[i] is Pawn otherPawn
                        && (otherPawn.RaceProps.Humanlike)
                        && otherPawn.Awake()
                    )
                    {
                        all_pawns.Add(otherPawn);
                    }
                }
                return false;
            }, 99999);
            return all_pawns;
        }
        public static bool MightBeSeen(List<Pawn> otherPawns, IntVec3 cell, Pawn pawn, int distSquared = sightDistSquared) //Used with ScanObservers()
        {
            return otherPawns.Any(x
                    => x.Position.DistanceToSquared(cell) < distSquared
                    && GenSight.LineOfSight(x.Position, cell, pawn.Map)
                    );
        }
    }
}
