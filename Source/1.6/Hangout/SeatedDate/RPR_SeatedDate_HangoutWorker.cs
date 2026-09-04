using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public enum RPR_SeatedDateKind { Dine, Drink, Relax }
    public class RPR_SeatedDate_HangoutWorker : RPR_HangoutWorker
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
        public static bool DebugStart(Pawn a, Pawn b)
        {
            return TryStartDate(a, b);
        }
        private static bool TryStartDate(Pawn a, Pawn b)
        {
            Thing table = FindDiningTableChairs(a, b, out Thing chair1, out Thing chair2);
            if (table == null) return false;
            if (!a.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || !b.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
            {
                return TryStartDateOfKind(a, b, RPR_SeatedDateKind.Relax, table, chair1, chair2);
            }

            // Cache both the kind and its weight to avoid recalculation
            List<(RPR_SeatedDateKind kind, float weight)> candidates = new(3);
            float dineWeight = DateKindWeight(RPR_SeatedDateKind.Dine, a, b);
            if (dineWeight > 0f) candidates.Add((RPR_SeatedDateKind.Dine, dineWeight));
            float drinkWeight = DateKindWeight(RPR_SeatedDateKind.Drink, a, b);
            if (drinkWeight > 0f) candidates.Add((RPR_SeatedDateKind.Drink, drinkWeight));
            float relaxWeight = DateKindWeight(RPR_SeatedDateKind.Relax, a, b);
            if (relaxWeight > 0f) candidates.Add((RPR_SeatedDateKind.Relax, relaxWeight));

            while (candidates.Count > 0)
            {
                var chosen = candidates.RandomElementByWeight(x => x.weight);
                Log.Message($"Trying to assign date kind: {chosen.kind.ToStringSafe()}");
                if (TryStartDateOfKind(a, b, chosen.kind, table, chair1, chair2)) return true;
                candidates.Remove(chosen);
            }

            return false;
        }
        /// 0 means the pair will not do this kind at all. Higher = preferred.
        private static float DateKindWeight(RPR_SeatedDateKind kind, Pawn a, Pawn b)
        {
            switch (kind)
            {
                case RPR_SeatedDateKind.Dine:
                    return DineScore(a, b);
                case RPR_SeatedDateKind.Drink:
                    return DrinkScore(a, b);
                default:
                    return RelaxScore(a, b);
            }
        }
        private static float DineScore(Pawn a, Pawn b)
        {
            float weight = 1f;
            float foodA = a.needs?.food?.CurLevelPercentage ?? 1f;
            float foodB = b.needs?.food?.CurLevelPercentage ?? 1f;
            float avgFood = (foodA + foodB) / 2f;
            if (avgFood > 0.85f) return 0f;
            if (avgFood < 0.5f)
                weight += 8f;
            if (a.story?.traits?.HasTrait(DefOfRPR.Gourmand) == true || b.story?.traits?.HasTrait(DefOfRPR.Gourmand) == true)
            {
                weight += 4f;
            }
            return weight;
        }
        private static float DrinkScore(Pawn a, Pawn b)
        {
            float weight = 1f;
            float currentHour = GenLocalDate.HourFloat(a);
            if (currentHour >= 3f && currentHour < 17f) return 0f;
            if (a.drugs != null || b.drugs != null) return 0f;
            if (a.IsTeetotaler() || b.IsTeetotaler()) return 0f;
            if (a.story?.traits?.DegreeOfTrait(TraitDefOf.DrugDesire) > 0 || b.story?.traits?.DegreeOfTrait(TraitDefOf.DrugDesire) > 0)
            {
                weight += 4f;
            }
            return weight;
        }
        private static float RelaxScore(Pawn a, Pawn b)
        {
            return 1f;
        }
        private static bool TryStartDateOfKind(Pawn a, Pawn b, RPR_SeatedDateKind kind, Thing table, Thing chair1, Thing chair2)
        {
            Thing itemA = null;
            Thing itemB = null;
            int countA = 0;
            int countB = 0;
            string activityName;
            JobDef jobDef = DefOfRPR.RPR_RelaxTogether;
            switch (kind)
            {
                case RPR_SeatedDateKind.Relax:
                    activityName = "RelaxDate";
                    break;
                case RPR_SeatedDateKind.Dine:
                    if (!TryFindMealsForBoth(a, b, out itemA, out countA, out itemB, out countB))
                        return false;
                    activityName = "DineDate";
                    jobDef = DefOfRPR.RPR_DineTogether;
                    break;
                case RPR_SeatedDateKind.Drink:
                    if (!TryFindDrinksForBoth(a, b, chair1.Position, chair2.Position, out itemA, out countA, out itemB, out countB))
                        return false;
                    activityName = "DrinkDate";
                    jobDef = DefOfRPR.RPR_DrinkTogether;
                    break;
                default:
                    return false;
            }
            Log.Message($"Trying to assign lord with {kind.ToStringSafe()}.");
            var lordJob = new RPR_SeatedDate_HangoutLord(a, b, activityName);
            Lord lord = LordMaker.MakeNewLord(a.Faction, lordJob, a.Map, new List<Pawn> { a, b });
            if (lord == null) return false;
            Log.Message($"LordAssigned.");
            lord.CurLordToil?.UpdateAllDuties();
            Log.Message($"Duty Updated.");

            Job jobA = MakeSeatedJob(jobDef, table, chair1, itemA, countA);
            Job jobB = MakeSeatedJob(jobDef, table, chair2, itemB, countB);

            // Recipient first — TryExecute runs inside the initiator's interaction tick.
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            Log.Message($"Job Started.");
            return true;
        }
        public static Job MakeSeatedJob(JobDef def, Thing table, Thing chair, Thing ingestible, int count)
        {
            Job job = JobMaker.MakeJob(def, table, chair);
            if (ingestible != null)
            {
                job.targetC = ingestible;
                job.count = count;
            }
            return job;
        }

        private const float MaxTableSearchDist = 40f;
        private static Thing FindDiningTableChairs(Pawn initiator, Pawn recipient, out Thing chair1, out Thing chair2)
        {
            chair1 = chair2 = null;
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
                if (!TryFindTwoChairsBesideTable(t, initiator, recipient, out var temp_chair1, out var temp_chair2)) continue;
                best = t;
                chair1 = temp_chair1;
                chair2 = temp_chair2;
                bestScore = score;
            }
            return best;
        }
        private static bool TryFindTwoChairsBesideTable(Thing table, Pawn a, Pawn b, out Thing chair1, out Thing chair2)
        {
            chair1 = chair2 = null;
            IntVec3 cell1 = IntVec3.Invalid;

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
                    chair1 = edifice;
                    continue;
                }
                if (edifice == chair1 && !edifice.def.building.multiSittable) continue;
                if (!b.CanReserveSittableOrSpot(cell)) continue;
                if (cell.VacuumConcernTo(b)) continue;
                if (!b.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;
                chair2 = edifice;
                return true;
            }
            chair1 = chair2 = null;
            return false;
        }
        public static bool TryFindDrinksForBoth(Pawn a, Pawn b, IntVec3 centerA, IntVec3 centerB,
            out Thing drinkA, out int countA, out Thing drinkB, out int countB)
        {
            drinkA = drinkB = null;
            countA = countB = 0;

            if (!TryFindDrink(a, centerA, out drinkA, out countA)) return false;
            if (countA <= 0) return Fail(ref drinkA, ref countA);

            Job scratch = JobMaker.MakeJob(JobDefOf.Ingest, drinkA);
            bool held = false;
            try
            {
                held = a.Map.reservationManager.Reserve(a, scratch, drinkA, maxPawns: 10, stackCount: countA, errorOnFailed: false);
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
                var targetCount = nurseableDrugs[j].ingestible.defaultNumToIngestAtOnce;
                drink = GenClosest.ClosestThing_Global_Reachable(center, ingester.Map, list,
                    PathEndMode.OnCell, TraverseParms.For(ingester), MaxItemDist,
                    t => ingester.CanReserve(t, 10, targetCount) && !t.Fogged() && !t.IsForbidden(ingester) && t.stackCount >= 1);

                if (drink != null)
                {
                    count = targetCount;
                    return true;
                }
            }
            drink = null; count = 0;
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
                held = a.Map.reservationManager.Reserve(a, scratch, foodA, maxPawns: FoodMaxPawns, stackCount: countA, errorOnFailed: false);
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
            return count > 0 || Fail(ref food, ref count);
        }

    }
}



// Cull later


//private static Thing FindDiningTableSpots(Pawn initiator, Pawn recipient, out IntVec3 spot1, out IntVec3 spot2)
//{
//    spot1 = spot2 = IntVec3.Invalid;
//    Map map = initiator.Map;
//    IntVec3 mid = new IntVec3((initiator.Position.x + recipient.Position.x) / 2, 0, (initiator.Position.z + recipient.Position.z) / 2);

//    Thing best = null;
//    float bestScore = float.MaxValue;

//    //List<Thing> candidates = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial); //Think about tables not assigned as gather spot.
//    var candidates = map.gatherSpotLister.activeSpots;
//    for (int i = 0; i < candidates.Count; i++)
//    {
//        Thing t = candidates[i].parent;
//        if (t.def.surfaceType != SurfaceType.Eat) continue;

//        float score = t.Position.DistanceToSquared(mid);
//        if (score >= bestScore) continue;
//        if (t.Position.DistanceToSquared(initiator.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
//        if (t.Position.DistanceToSquared(recipient.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
//        if (t.IsForbidden(initiator) || t.IsForbidden(recipient)) continue;
//        if (!initiator.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
//        if (!recipient.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
//        if (!TryFindTwoSeatsBesideTable(t, initiator, recipient, out var temp_pos1, out var temp_pos2)) continue;
//        best = t;
//        spot1 = temp_pos1;
//        spot2 = temp_pos2;
//        bestScore = score;
//    }
//    return best;
//}
//private static bool TryFindTwoSeatsBesideTable(Thing table, Pawn a, Pawn b, out IntVec3 cell1, out IntVec3 cell2)
//{
//    cell1 = cell2 = IntVec3.Invalid;
//    Building edifice1 = null;

//    foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(table))
//    {
//        Building edifice = cell.GetEdifice(table.Map);
//        if (edifice == null) continue;
//        if (!edifice.def.building.isSittable || edifice.Fogged()) continue;
//        if (edifice.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;

//        if (!cell1.IsValid)
//        {
//            if (!a.CanReserveSittableOrSpot(cell)) continue;
//            if (cell.VacuumConcernTo(a)) continue;
//            if (!a.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;

//            cell1 = cell;
//            edifice1 = edifice;
//            continue;
//        }
//        if (edifice == edifice1 && !edifice.def.building.multiSittable) continue;
//        if (!b.CanReserveSittableOrSpot(cell)) continue;
//        if (cell.VacuumConcernTo(b)) continue;
//        if (!b.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;
//        cell2 = cell;
//        return true;
//    }
//    cell1 = cell2 = IntVec3.Invalid;
//    return false;
//}
//public static class RPR_DateUtility
//{
//    private const float GatherRadius = 3.9f;

//    private static readonly int NumRadiusCells = GenRadial.NumCellsInRadius(GatherRadius);

//    // ---------- spot ----------

//    public static Thing FindGatherSpot(Pawn a, Pawn b, bool needsTable)
//    {
//        var spots = a.Map.gatherSpotLister.activeSpots;
//        if (spots.NullOrEmpty()) return null;

//        IntVec3 mid = MidCell(a, b);
//        Thing best = null;
//        float bestDist = float.MaxValue;

//        for (int i = 0; i < spots.Count; i++)
//        {
//            Thing t = spots[i].parent;
//            if (needsTable && t.def.surfaceType != SurfaceType.Eat) continue;

//            float d = t.Position.DistanceToSquared(mid);
//            if (d >= bestDist) continue;
//            if (t.IsForbidden(a) || t.IsForbidden(b) || t.Fogged()) continue;
//            if (!t.IsSociallyProper(a) || !t.IsSociallyProper(b)) continue;
//            if (!t.IsPoliticallyProper(a) || !t.IsPoliticallyProper(b)) continue;
//            if (t.Position.VacuumConcernTo(a) || t.Position.VacuumConcernTo(b)) continue;
//            if (!a.CanReach(t, PathEndMode.Touch, Danger.None)) continue;
//            if (!b.CanReach(t, PathEndMode.Touch, Danger.None)) continue;

//            best = t; bestDist = d;
//        }
//        return best;
//    }

//    public static IntVec3 MidCell(Pawn a, Pawn b)
//    {
//        IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0,
//                                (a.Position.z + b.Position.z) / 2);
//        if (!mid.InBounds(a.Map) || !mid.Standable(a.Map)) mid = a.Position;
//        return mid;
//    }

//    public static IntVec3 FindAnchor(Pawn a, Pawn b, Thing spot)
//    {
//        if (spot != null && spot.Spawned) return spot.Position;
//        IntVec3 root = MidCell(a, b);
//        IntVec3 c = CellFinder.RandomClosewalkCellNear(root, a.Map, 4,
//            x => x.Standable(a.Map) && !x.IsForbidden(a) && !x.IsForbidden(b));
//        return c.IsValid ? c : root;
//    }

//    // ---------- seats ----------

//    public static bool TryFindSeat(Pawn pawn, Thing spot, IntVec3 anchor,
//                                Thing excludeChair, IntVec3 excludeCell,
//                                out RPR_DateSeat seat)
//    {
//        seat = default;

//        if (spot != null && spot.Spawned)
//        {
//            foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(spot))
//            {
//                Building b = cell.GetEdifice(spot.Map);
//                if (b == null || b.def.building?.isSittable != true) continue;
//                if (b == excludeChair) continue;
//                if (b.Fogged() || b.IsForbidden(pawn)) continue;
//                if (b.Position.VacuumConcernTo(pawn)) continue;

//                var throne = b.TryGetComp<CompAssignableToPawn_Throne>();
//                if (throne != null && !throne.AssignedPawns.Contains(pawn)) continue;
//                if (!Toils_Ingest.TryFindFreeSittingSpotOnThing(b, pawn, out IntVec3 sit)) continue;
//                if (sit == excludeCell) continue;
//                if (!pawn.CanReach(sit, PathEndMode.OnCell, Danger.Deadly)) continue;

//                seat = new RPR_DateSeat { chair = b, cell = sit };
//                return true;
//            }
//        }

//        if (TryFindSitSpotOnGroundNear(anchor, pawn, excludeCell, out IntVec3 ground))
//        {
//            seat = new RPR_DateSeat { chair = null, cell = ground };
//            return true;
//        }
//        return false;
//    }

//    private static bool TryFindSitSpotOnGroundNear(IntVec3 center, Pawn sitter,
//                                                IntVec3 exclude, out IntVec3 result)
//    {
//        for (int i = 0; i < 30; i++)
//        {
//            IntVec3 c = center + GenRadial.RadialPattern[Rand.Range(1, NumRadiusCells)];
//            if (c == exclude) continue;
//            if (!c.InBounds(sitter.Map)) continue;
//            if (c.GetEdifice(sitter.Map) != null) continue;
//            if (c.Fogged(sitter.Map) || c.VacuumConcernTo(sitter)) continue;
//            if (!sitter.CanReserveAndReach(c, PathEndMode.OnCell, Danger.None)) continue;
//            if (!GenSight.LineOfSight(center, c, sitter.Map, skipFirstCell: true)) continue;
//            result = c;
//            return true;
//        }
//        result = IntVec3.Invalid;
//        return false;
//    }

//    // ---------- items ----------

//    public static bool TryFindMeal(Pawn pawn, out Thing food, out int count)
//    {
//        food = null; count = 0;
//        if ((pawn.needs?.food?.CurLevelPercentage ?? 1f) > 0.92f) return false;
//        if (!FoodUtility.TryFindBestFoodSourceFor(pawn, pawn, false,
//                out food, out ThingDef foodDef, false, false) || food == null)
//            return false;
//        if (food.IsForbidden(pawn) || !pawn.CanReserve(food)) { food = null; return false; }

//        count = FoodUtility.WillIngestStackCountOf(pawn, foodDef,
//            FoodUtility.GetNutrition(pawn, food, foodDef));
//        return true;
//    }


//    // ---------- job construction ----------

//    public static Job MakeSeatedJob(Thing chair, Thing item, int count)
//    {
//        Job job = JobMaker.MakeJob(DefOfRPR.RPR_DateSeated, item, chair);
//        job.count = count;
//        return job;
//    }

//    public static Job MakeWanderJob(Thing spot)
//    {
//        return JobMaker.MakeJob(DefOfRPR.RPR_DateWander,
//            spot != null && spot.Spawned ? (LocalTargetInfo)spot : LocalTargetInfo.Invalid);
//    }
//}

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