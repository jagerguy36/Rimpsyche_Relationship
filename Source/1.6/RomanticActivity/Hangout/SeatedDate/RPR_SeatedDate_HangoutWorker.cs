using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public enum RPR_SeatedDateKind { Dine, Drink, Relax }
    public class RPR_SeatedDate_HangoutWorker : RPR_HangoutWorker
    {
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient, bool isRomantic = false)
        {
            return TryStartDate(initiator, recipient, isRomantic);
        }
        private static readonly List<(RPR_SeatedDateKind kind, float weight)> candidates = new(3);
        private static bool TryStartDate(Pawn a, Pawn b, bool isRomantic)
        {
            Thing table = FindDiningTableChairs(a, b, out Thing chair1, out IntVec3 seatSpot1, out Thing chair2, out IntVec3 seatSpot2);
            if (table == null) return false;
            // Incacpable of carrying stuff means only relax date is possible
            if (!a.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) || !b.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation))
                return TryStartDateOfKind(a, b, isRomantic, RPR_SeatedDateKind.Relax, table, chair1, seatSpot1, chair2, seatSpot2);

            // Weight calculation
            candidates.Clear();
            float dineWeight = DateKindWeight(RPR_SeatedDateKind.Dine, a, b);
            if (dineWeight > 0f) candidates.Add((RPR_SeatedDateKind.Dine, dineWeight));
            float drinkWeight = DateKindWeight(RPR_SeatedDateKind.Drink, a, b);
            if (drinkWeight > 0f) candidates.Add((RPR_SeatedDateKind.Drink, drinkWeight));
            float relaxWeight = DateKindWeight(RPR_SeatedDateKind.Relax, a, b);
            if (relaxWeight > 0f) candidates.Add((RPR_SeatedDateKind.Relax, relaxWeight));

            while (candidates.Count > 0)
            {
                var chosen = candidates.RandomElementByWeight(x => x.weight);
                if (TryStartDateOfKind(a, b, isRomantic, chosen.kind, table, chair1, seatSpot1, chair2, seatSpot2)) return true;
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
            if (a.drugs == null || b.drugs == null) return 0f;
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
        private static bool TryStartDateOfKind(Pawn a, Pawn b, bool isRomantic, RPR_SeatedDateKind kind, Thing table, Thing chair1, IntVec3 spot1, Thing chair2, IntVec3 spot2)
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
                    activityName = "Relax";
                    break;
                case RPR_SeatedDateKind.Dine:
                    if (!TryFindMealsForBoth(a, b, out itemA, out countA, out itemB, out countB))
                        return false;
                    activityName = "Dine";
                    jobDef = DefOfRPR.RPR_DineTogether;
                    break;
                case RPR_SeatedDateKind.Drink:
                    if (!TryFindDrinksForBoth(a, b, spot1, spot2, out itemA, out countA, out itemB, out countB))
                        return false;
                    activityName = "Drink";
                    jobDef = DefOfRPR.RPR_DrinkTogether;
                    break;
                default:
                    return false;
            }
            Job jobA = MakeSeatedJob(jobDef, b, spot1, table, itemA, countA);
            Job jobB = MakeSeatedJob(jobDef, a, spot2, table, itemB, countB);

            // Recipient first — TryExecute runs inside the initiator's interaction tick.
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            if (a.jobs.curDriver is not RPR_SeatedDate_JobDriver aDriver) return false;
            if (b.jobs.curDriver is not RPR_SeatedDate_JobDriver bDriver) return false;
            HangoutKind hangoutKind = !isRomantic ? HangoutKind.Friendly : RPR_InteractionUtility.IsDatingOrCommitted(a, b) ? HangoutKind.Date : HangoutKind.Sweet;
            //aDriver
            aDriver.hangoutKind = hangoutKind;
            aDriver.activityName = activityName;
            aDriver.isInitiator = true;
            //bDriver
            bDriver.hangoutKind = hangoutKind;
            bDriver.activityName = activityName;
            return true;
        }
        public static Job MakeSeatedJob(JobDef def, Pawn partner, IntVec3 spot, Thing table, Thing ingestible, int count)
        {
            Job job = JobMaker.MakeJob(def, partner, spot);
            job.targetQueueB = [table];
            if (ingestible != null)
            {
                job.targetC = ingestible;
                job.count = count;
            }
            return job;
        }

        private const float MaxTableSearchDist = 40f;
        private static Thing FindDiningTableChairs(Pawn initiator, Pawn recipient, out Thing chair1, out IntVec3 spot1, out Thing chair2, out IntVec3 spot2)
        {
            chair1 = chair2 = null;
            spot1 = spot2 = IntVec3.Invalid;
            Map map = initiator.Map;
            IntVec3 mid = new IntVec3((initiator.Position.x + recipient.Position.x) / 2, 0, (initiator.Position.z + recipient.Position.z) / 2);

            Thing best = null;
            float bestScore = float.MaxValue;

            for (int d = 0; d < RelationshipDatabase.EatSurfaceThingDefs.Count; d++)
            {
                List<Thing> tables = map.listerThings.ThingsOfDef(RelationshipDatabase.EatSurfaceThingDefs[d]);
                for (int i = 0; i < tables.Count; i++)
                {
                    Thing t = tables[i];

                    float score = t.Position.DistanceToSquared(mid);
                    if (score >= bestScore) continue;
                    if (t.Position.DistanceToSquared(initiator.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
                    if (t.Position.DistanceToSquared(recipient.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
                    // TryFindChairOrSpot eating rule
                    if (t.Faction != Faction.OfPlayer && (initiator.Faction == Faction.OfPlayer || recipient.Faction == Faction.OfPlayer)) continue;
                    if (t.IsForbidden(initiator) || t.IsForbidden(recipient)) continue;
                    if (!initiator.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
                    if (!recipient.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
                    if (!TryFindTwoChairsBesideTable(t, initiator, recipient, out var temp_chair1, out var temp_spot1, out var temp_chair2, out var temp_spot2)) continue;
                    best = t;
                    chair1 = temp_chair1;
                    spot1 = temp_spot1;
                    chair2 = temp_chair2;
                    spot2 = temp_spot2;
                    bestScore = score;
                }
            }
            return best;
        }
        private static readonly List<IntVec3> tmpTableCells = [];
        private static bool TryFindTwoChairsBesideTable(Thing table, Pawn a, Pawn b, out Thing chair1, out IntVec3 spot1, out Thing chair2, out IntVec3 spot2)
        {
            Map map = table.Map;
            spot1 = spot2 = IntVec3.Invalid;
            chair1 = chair2 = null;
            tmpTableCells.Clear();
            foreach (IntVec3 c in GenAdj.CellsAdjacentCardinal(table))
                if (c.InBounds(map)) tmpTableCells.Add(c);

            for (int i = 0; i < tmpTableCells.Count; i++)
            {
                IntVec3 ca = tmpTableCells[i];
                Building edA = ca.GetEdifice(map);
                if (edA == null || !edA.def.building.isSittable || edA.Fogged()) continue;
                if (edA.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;
                if (!a.CanReserveSittableOrSpot(ca)) continue;
                if (ca.VacuumConcernTo(a)) continue;
                if (!a.CanReach(ca, PathEndMode.OnCell, Danger.Deadly)) continue;

                for (int j = 0; j < tmpTableCells.Count; j++)
                {
                    if (j == i) continue;
                    IntVec3 cb = tmpTableCells[j];
                    Building edB = cb.GetEdifice(map);
                    if (edB == null || !edB.def.building.isSittable || edB.Fogged()) continue;
                    if (edB.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;
                    // A non-multiSittable edifice resolves to one reservation regardless of cell.
                    if (edB == edA && !edB.def.building.multiSittable) continue;
                    if (!b.CanReserveSittableOrSpot(cb)) continue;
                    if (cb.VacuumConcernTo(b)) continue;
                    if (!b.CanReach(cb, PathEndMode.OnCell, Danger.Deadly)) continue;
                    spot1 = ca; chair1 = edA; spot2 = cb; chair2 = edB;
                    return true;
                }
            }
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
                if (policy[i].allowedForJoy && policy[i].drug.ingestible.nurseable && (policy[i].drug.ingestible.foodType & FoodTypeFlags.Fluid) != 0)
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