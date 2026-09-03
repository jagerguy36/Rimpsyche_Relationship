using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_DineTogether_HangoutWorker : RPR_HangoutWorker
    {
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient)
        {
            if (!RelationUtility.CanDoActivitiesNow(initiator, recipient)) return false;
            if (initiator.Faction == null) return false;
            if (TryStartDate(initiator, recipient)) return true;
            return false;
        }
        private static bool TryStartDate(Pawn a, Pawn b)
        {
            Thing table = FindDiningTableSpots(a, b, out IntVec3 spot1, out IntVec3 spot2);
            if (table == null) return false;

            var candidates = new List<RPR_DateKind> { RPR_DateKind.Dine, RPR_DateKind.Drink }
                .Where(k => DateKindWeight(k, a, b) > 0f).ToList();

            while (candidates.Count > 0)
            {
                RPR_DateKind kind = candidates.RandomElementByWeight(k => DateKindWeight(k, a, b));
                if (TryStartDateOfKind(a, b, kind, table, spot1, spot2)) return true;
                candidates.Remove(kind);
            }
            return false;
        }
        public enum RPR_DateKind { Dine, Drink }

        /// 0 means the pair will not do this kind at all. Higher = preferred.
        private static float DateKindWeight(RPR_DateKind kind, Pawn a, Pawn b)
        {
            switch (kind)
            {
                case RPR_DateKind.Dine:
                {
                    bool hungry = (a.needs?.food?.CurLevelPercentage ?? 1f) < 0.55f
                            || (b.needs?.food?.CurLevelPercentage ?? 1f) < 0.55f;
                    return hungry ? 8f : 2f;
                }
                case RPR_DateKind.Drink:
                    if (!CouldNurse(a) || !CouldNurse(b)) return 0f;   // hard veto
                    return 3f;
                default:
                    return 0f;
            }
        }
        private static bool TryStartDateOfKind(Pawn a, Pawn b, RPR_DateKind kind, Thing table, IntVec3 spot1, IntVec3 spot2)
        {
            Thing itemA, itemB;
            int countA, countB;
            switch (kind)
            {
                case RPR_DateKind.Dine:
                    if (!TryFindMealsForBoth(a, b, out itemA, out countA, out itemB, out countB))
                        return false;
                    break;
                case RPR_DateKind.Drink:
                    if (!TryFindDrinksForBoth(a, b, spot1, spot2, out itemA, out countA, out itemB, out countB))
                        return false;
                    break;
                default:
                    return false;
            }

            var lordJob = new RPR_DineTogether_HangoutLord(a, b);
            Lord lord = LordMaker.MakeNewLord(a.Faction, lordJob, a.Map, new List<Pawn> { a, b });
            if (lord == null) return false;
            lord.CurLordToil?.UpdateAllDuties();

            Job jobA = MakeSeatedJob(spot1, itemA, countA);
            Job jobB = MakeSeatedJob(spot2, itemB, countB);

            // Recipient first — TryExecute runs inside the initiator's interaction tick.
            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            return true;
        }
        public static Job MakeSeatedJob(IntVec3 spot, Thing item, int count)
        {
            Job job = JobMaker.MakeJob(DefOfRPR.RPR_DateSeated, item, spot);
            job.count = count;
            return job;
        }

        private const float MaxTableSearchDist = 40f;
        private static Thing FindDiningTableSpots(Pawn initiator, Pawn recipient, out Intvec3 spot1, out Intvec3 spot2)
        {
            spot1 = spot2 = IntVec3.Invalid;
            Map map = initiator.Map;
            IntVec3 mid = new IntVec3((initiator.Position.x + recipient.Position.x) / 2, 0, (initiator.Position.z + recipient.Position.z) / 2);

            Thing best = null;
            float bestScore = float.MaxValue;
            
            //List<Thing> candidates = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial); //Think about tables not assigned as gather spot.
            var candidates = map.gatherSpotLister.activeSpots;
            for (int i = 0; i < candidates.Count; i++)
            {
                Thing t = candidates[i].parent;
                if (t.def.surfaceType != SurfaceType.Eat) continue;

                float score = t.Position.DistanceToSquared(mid);
                if (score >= bestScore) continue;
                if (t.Position.DistanceToSquared(initiator.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
                if (t.Position.DistanceToSquared(recipient.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
                if (t.IsForbidden(initiator) || t.IsForbidden(recipient)) continue;
                if (!initiator.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
                if (!recipient.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
                if (!TryFindTwoSeatsBesideTable(t, initiator, recipient, out var temp_pos1, out var temp_pos2)) continue;
                best = t;
                spot1 = temp_chair1;
                spot2 = temp_chair2;
                bestScore = score;
            }
            return best;
        }
        private static bool TryFindTwoSeatsBesideTable(Thing table, Pawn a, Pawn b, out IntVec3 cell1, out IntVec3 cell2)
        {
            cell1 = cell2 = IntVec3.Invalid;
            Building edifice1 = null;

            foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(table))
            {
                Building edifice = cell.GetEdifice(table.Map);
                if (edifice == null) continue;
                if (!edifice.def.building.isSittable || edifice.Fogged()) continue;
                if (edifice.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;

                if (!cell1.IsValid)
                {
                    if (!a.CanReserveSittableOrSpot(cell)) continue;
                    if (cell.VacuumConcernTo(a)) continue;
                    if (!a.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;

                    cell1 = cell;
                    edifice1 = edifice;
                    continue;
                }
                if (edifice == edifice1 && !edifice.def.building.multiSittable) continue;
                if (!b.CanReserveSittableOrSpot(cell)) continue;
                if (cell.VacuumConcernTo(b)) continue;
                if (!b.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;
                cell2 = cell;
                return true;
            }

            cell1 = cell2 = IntVec3.Invalid;
            return false;
        }
        private static bool PrefersFoodOverDrinkForDate(Pawn initiator, Pawn recipient)
        {
            bool hungry = (initiator.needs?.food?.CurLevelPercentage ?? 1f) < 0.55f || (recipient.needs?.food?.CurLevelPercentage ?? 1f) < 0.55f;
            bool bothDrinkers = CouldNurse(initiator) && CouldNurse(recipient);
            return true;
        }
        public static bool TryFindDrinksForBoth(Pawn a, Pawn b, IntVec3 centerA, IntVec3 centerB,
            out Thing drinkA, out int countA, out Thing drinkB, out int countB)
        {
            drinkA = drinkB = null;
            countA = countB = 0;

            if (!TryFindDrink(a, centerA, out drinkA, out countA)) return false;

            Job scratch = JobMaker.MakeJob(JobDefOf.Ingest, drinkA);
            bool held = false;
            try
            {
                // maxPawns 1 / stackCount -1 matches JobDriver_SocialRelax.
                held = a.Map.reservationManager.Reserve(a, scratch, drinkA,
                    maxPawns: 1, stackCount: -1, errorOnFailed: false);

                if (!TryFindDrink(b, centerB, out drinkB, out countB))
                {
                    drinkB = null; countB = 0;
                }
            }
            finally
            {
                if (held) a.Map.reservationManager.Release(drinkA, a, scratch);
            }

            return drinkB != null || Fail(ref drinkA, ref countA);
        }

        private static bool CouldNurse(Pawn p) => p.drugs != null && !p.IsTeetotaler() && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

        // Lifted from JoyGiver_SocialRelax.TryFindIngestibleToNurse.
        private const float MaxItemDist = 40f;
        private static readonly List<ThingDef> nurseableDrugs = new List<ThingDef>();
        public static bool TryFindDrink(Pawn ingester, IntVec3 center, out Thing drink, out int count)
        {
            drink = null; count = 0;
            if (ingester.IsTeetotaler()) return false;
            if (!new HistoryEvent(HistoryEventDefOf.IngestedRecreationalDrug, ingester.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo()) return false;
            if (ingester.drugs == null) return false;

            nurseableDrugs.Clear();
            DrugPolicy policy = ingester.drugs.CurrentPolicy;
            for (int i = 0; i < policy.Count; i++)
                if (policy[i].allowedForJoy && policy[i].drug.ingestible.nurseable)
                    nurseableDrugs.Add(policy[i].drug);
            nurseableDrugs.Shuffle();

            for (int j = 0; j < nurseableDrugs.Count; j++)
            {
                List<Thing> list = ingester.Map.listerThings.ThingsOfDef(nurseableDrugs[j]);
                if (list.Count == 0) continue;
                drink = GenClosest.ClosestThing_Global_Reachable(center, ingester.Map, list,
                    PathEndMode.OnCell, TraverseParms.For(ingester), MaxItemDist,
                    t => ingester.CanReserve(t) && !t.Fogged() && !t.IsForbidden(ingester) && t.stackCount >= 1);

                if (drink != null)
                {
                    count = Mathf.Min(drink.stackCount, drink.def.ingestible.defaultNumToIngestAtOnce);
                    return true;
                }
            }
            drink = null;
            return false;
        }
        private const int FoodMaxPawns = 10;   // matches JobDriver_Ingest and FoodUtility
        private static bool Fail(ref Thing food, ref int count)
        {
            food = null; count = 0; return false;
        }
        /// Holds A's share under a throwaway job while B searches
        /// The reservation below belongs to no pawn's job tracker — only the finally block
        /// releases it. Do not add an early return inside the try.
        public static bool TryFindMealsForBoth(Pawn a, Pawn b, out Thing foodA, out int countA, out Thing foodB, out int countB)
        {
            foodA = foodB = null;
            countA = countB = 0;

            if (!TryFindMeal(a, out foodA, out countA)) return false;
            if (countA <= 0) return Fail(ref foodA, ref countA);

            Job scratch = JobMaker.MakeJob(JobDefOf.Ingest, foodA);
            bool held = false;
            try
            {
                held = a.Map.reservationManager.Reserve(a, scratch, foodA, maxPawns: FoodMaxPawns, stackCount: amountA, errorOnFailed: false);
                if (!TryFindMeal(b, out foodB, out countB))
                {
                    foodB = null; countB = 0;
                }
            }
            finally
            {
                if (held) a.Map.reservationManager.Release(foodA, a, scratch);
            }

            return foodB != null || Fail(ref foodA, ref countA);
        }
        public static bool TryFindMeal(Pawn pawn, out Thing food, out int count)
        {
            food = null; count = 0;
            Need_Food need = pawn.needs?.food;
            if (need == null) return false;

            bool desperate = need.CurCategory == HungerCategory.Starving;

            food = FoodUtility.BestFoodSourceOnMap(pawn, pawn, desperate, out ThingDef foodDef,
                allowDrug: false, // drinking is its own date kind
                allowCorpse: false,
                calculateWantedStackCount: true, //Only allow full counted stack food. This rids of the need to check for GetMaxAmountToPickup during TryFindMealsForBoth
                allowDispenserFull: false, // dispensers reserve maxPawns 1; both pawns can't use one
                allowDispenserEmpty: false);
            if (food == null) return false;

            count = FoodUtility.WillIngestStackCountOf(pawn, foodDef,
                FoodUtility.GetNutrition(pawn, food, foodDef));
            return count > 0 || Fail(ref food);
        }

    }


    // Cull later

    public static class RPR_DateUtility
    {
        private const float GatherRadius = 3.9f;

        private static readonly int NumRadiusCells = GenRadial.NumCellsInRadius(GatherRadius);

        // ---------- spot ----------

        public static Thing FindGatherSpot(Pawn a, Pawn b, bool needsTable)
        {
            var spots = a.Map.gatherSpotLister.activeSpots;
            if (spots.NullOrEmpty()) return null;

            IntVec3 mid = MidCell(a, b);
            Thing best = null;
            float bestDist = float.MaxValue;

            for (int i = 0; i < spots.Count; i++)
            {
                Thing t = spots[i].parent;
                if (needsTable && t.def.surfaceType != SurfaceType.Eat) continue;

                float d = t.Position.DistanceToSquared(mid);
                if (d >= bestDist) continue;
                if (t.IsForbidden(a) || t.IsForbidden(b) || t.Fogged()) continue;
                if (!t.IsSociallyProper(a) || !t.IsSociallyProper(b)) continue;
                if (!t.IsPoliticallyProper(a) || !t.IsPoliticallyProper(b)) continue;
                if (t.Position.VacuumConcernTo(a) || t.Position.VacuumConcernTo(b)) continue;
                if (!a.CanReach(t, PathEndMode.Touch, Danger.None)) continue;
                if (!b.CanReach(t, PathEndMode.Touch, Danger.None)) continue;

                best = t; bestDist = d;
            }
            return best;
        }

        public static IntVec3 MidCell(Pawn a, Pawn b)
        {
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0,
                                    (a.Position.z + b.Position.z) / 2);
            if (!mid.InBounds(a.Map) || !mid.Standable(a.Map)) mid = a.Position;
            return mid;
        }

        public static IntVec3 FindAnchor(Pawn a, Pawn b, Thing spot)
        {
            if (spot != null && spot.Spawned) return spot.Position;
            IntVec3 root = MidCell(a, b);
            IntVec3 c = CellFinder.RandomClosewalkCellNear(root, a.Map, 4,
                x => x.Standable(a.Map) && !x.IsForbidden(a) && !x.IsForbidden(b));
            return c.IsValid ? c : root;
        }

        // ---------- seats ----------

        public static bool TryFindSeat(Pawn pawn, Thing spot, IntVec3 anchor,
                                    Thing excludeChair, IntVec3 excludeCell,
                                    out RPR_DateSeat seat)
        {
            seat = default;

            if (spot != null && spot.Spawned)
            {
                foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(spot))
                {
                    Building b = cell.GetEdifice(spot.Map);
                    if (b == null || b.def.building?.isSittable != true) continue;
                    if (b == excludeChair) continue;
                    if (b.Fogged() || b.IsForbidden(pawn)) continue;
                    if (b.Position.VacuumConcernTo(pawn)) continue;

                    var throne = b.TryGetComp<CompAssignableToPawn_Throne>();
                    if (throne != null && !throne.AssignedPawns.Contains(pawn)) continue;
                    if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(b, pawn, out IntVec3 sit)) continue;
                    if (sit == excludeCell) continue;
                    if (!pawn.CanReach(sit, PathEndMode.OnCell, Danger.Deadly)) continue;

                    seat = new RPR_DateSeat { chair = b, cell = sit };
                    return true;
                }
            }

            if (TryFindSitSpotOnGroundNear(anchor, pawn, excludeCell, out IntVec3 ground))
            {
                seat = new RPR_DateSeat { chair = null, cell = ground };
                return true;
            }
            return false;
        }

        private static bool TryFindSitSpotOnGroundNear(IntVec3 center, Pawn sitter,
                                                    IntVec3 exclude, out IntVec3 result)
        {
            for (int i = 0; i < 30; i++)
            {
                IntVec3 c = center + GenRadial.RadialPattern[Rand.Range(1, NumRadiusCells)];
                if (c == exclude) continue;
                if (!c.InBounds(sitter.Map)) continue;
                if (c.GetEdifice(sitter.Map) != null) continue;
                if (c.Fogged(sitter.Map) || c.VacuumConcernTo(sitter)) continue;
                if (!sitter.CanReserveAndReach(c, PathEndMode.OnCell, Danger.None)) continue;
                if (!GenSight.LineOfSight(center, c, sitter.Map, skipFirstCell: true)) continue;
                result = c;
                return true;
            }
            result = IntVec3.Invalid;
            return false;
        }

        // ---------- items ----------

        public static bool TryFindMeal(Pawn pawn, out Thing food, out int count)
        {
            food = null; count = 0;
            if ((pawn.needs?.food?.CurLevelPercentage ?? 1f) > 0.92f) return false;
            if (!FoodUtility.TryFindBestFoodSourceFor(pawn, pawn, false,
                    out food, out ThingDef foodDef, false, false) || food == null)
                return false;
            if (food.IsForbidden(pawn) || !pawn.CanReserve(food)) { food = null; return false; }

            count = FoodUtility.WillIngestStackCountOf(pawn, foodDef,
                FoodUtility.GetNutrition(pawn, food, foodDef));
            return true;
        }


        // ---------- job construction ----------

        public static Job MakeSeatedJob(Thing chair, Thing item, int count)
        {
            Job job = JobMaker.MakeJob(DefOfRPR.RPR_DateSeated, item, chair);
            job.count = count;
            return job;
        }

        public static Job MakeWanderJob(Thing spot)
        {
            return JobMaker.MakeJob(DefOfRPR.RPR_DateWander,
                spot != null && spot.Spawned ? (LocalTargetInfo)spot : LocalTargetInfo.Invalid);
        }
    }
}


//Thing spot = RPR_DateUtility.FindGatherSpot(initiator, recipient, needsTable);
//if (needsTable && spot == null) return false;

//IntVec3 anchor = RPR_DateUtility.FindAnchor(initiator, recipient, spot);
//if (!anchor.IsValid) return false;
////TODO: no sitting on the ground.
//if (seated)
//{
//    if (!RPR_DateUtility.TryFindSeat(initiator, spot, anchor, null, IntVec3.Invalid, out seatA)) return false;
//    if (!RPR_DateUtility.TryFindSeat(recipient, spot, anchor, seatA.chair, seatA.cell, out seatB)) return false;
//}

//var lordJob = new RPR_SocializeTogether_HangoutLord(initiator, recipient, kind, spot, anchor);
//Lord lord = LordMaker.MakeNewLord(initiator.Faction, lordJob, initiator.Map, new List<Pawn> { initiator, recipient });
//if (lord == null) return false;
//lord.CurLordToil?.UpdateAllDuties();

//// Build both jobs before starting either, so the two reservations can't interleave.
//Job jobA = seated ? RPR_DateUtility.MakeSeatedJob(spot, seatA, itemA, countA)
//                : RPR_DateUtility.MakeWanderJob(spot);
//Job jobB = seated ? RPR_DateUtility.MakeSeatedJob(spot, seatB, itemB, countB)
//                : RPR_DateUtility.MakeWanderJob(spot);

//// Initiator last: TryExecute runs inside its interaction tick.
//recipient.jobs.StartJob(jobB, JobCondition.InterruptForced, null,
//    resumeCurJobAfterwards: false, cancelBusyStances: true);
//initiator.jobs.StartJob(jobA, JobCondition.InterruptForced, null,
//    resumeCurJobAfterwards: false, cancelBusyStances: true);
//return true;