using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SocializeTogether_HangoutWorker : RPR_HangoutWorker
    {
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 1f;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient)
        {
            if (!RelationUtility.CanDoActivitiesNow(initiator, recipient)) return false;
            if (initiator.Faction == null) return false;

            foreach (RPR_DateKind kind in KindsInPreferenceOrder(initiator, recipient))
            {
                if (TryStartDate(initiator, recipient, kind)) return true;
            }
            return false;
        }

        private static bool TryStartDate(Pawn initiator, Pawn recipient, RPR_DateKind kind)
        {
            bool seated = kind != RPR_DateKind.Wander;
            bool needsTable = kind == RPR_DateKind.Dine;

            Thing spot = RPR_DateUtility.FindGatherSpot(initiator, recipient, needsTable);
            if (needsTable && spot == null) return false;          // no table, try another kind

            IntVec3 anchor = RPR_DateUtility.FindAnchor(initiator, recipient, spot);
            if (!anchor.IsValid) return false;

            RPR_DateSeat seatA = default, seatB = default;
            if (seated)
            {
                if (!RPR_DateUtility.TryFindSeat(initiator, spot, anchor,
                        null, IntVec3.Invalid, out seatA)) return false;
                if (!RPR_DateUtility.TryFindSeat(recipient, spot, anchor,
                        seatA.chair, seatA.cell, out seatB)) return false;
            }

            // Items are optional per pawn: a teetotaler simply doesn't drink.
            Thing itemA = null, itemB = null;
            int countA = 0, countB = 0;
            if (kind == RPR_DateKind.Dine)
            {
                RPR_DateUtility.TryFindMeal(initiator, out itemA, out countA);
                RPR_DateUtility.TryFindMeal(recipient, out itemB, out countB);
                if (itemA == null && itemB == null) return false;   // pointless dinner date
                if (itemA != null && itemA == itemB && itemA.stackCount < countA + countB)
                {
                    itemB = null; countB = 0;                       // don't fight over one stack
                }
            }
            else if (kind == RPR_DateKind.Drink)
            {
                RPR_DateUtility.TryFindDrink(initiator, anchor, out itemA, out countA);
                RPR_DateUtility.TryFindDrink(recipient, anchor, out itemB, out countB);
                if (itemA == null && itemB == null) return false;
                if (itemA != null && itemA == itemB && itemA.stackCount < countA + countB)
                {
                    itemB = null; countB = 0;
                }
            }

            var lordJob = new RPR_SocializeTogether_HangoutLord(initiator, recipient, kind, spot, anchor);
            Lord lord = LordMaker.MakeNewLord(initiator.Faction, lordJob, initiator.Map,
                new List<Pawn> { initiator, recipient });
            if (lord == null) return false;
            lord.CurLordToil?.UpdateAllDuties();

            // Build both jobs before starting either, so the two reservations can't interleave.
            Job jobA = seated ? RPR_DateUtility.MakeSeatedJob(spot, seatA, itemA, countA)
                            : RPR_DateUtility.MakeWanderJob(spot);
            Job jobB = seated ? RPR_DateUtility.MakeSeatedJob(spot, seatB, itemB, countB)
                            : RPR_DateUtility.MakeWanderJob(spot);

            // Initiator last: TryExecute runs inside its interaction tick.
            recipient.jobs.StartJob(jobB, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            initiator.jobs.StartJob(jobA, JobCondition.InterruptForced, null,
                resumeCurJobAfterwards: false, cancelBusyStances: true);
            return true;
        }

        private const float MaxTableSearchDist = 40f;

        private static Thing FindDiningTable(Pawn initiator, Pawn recipient)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((initiator.Position.x + recipient.Position.x) / 2, 0,
                                    (initiator.Position.z + recipient.Position.z) / 2);

            Thing best = null;
            float bestScore = float.MaxValue;

            List<Thing> candidates = map.listerThings.ThingsInGroup(ThingRequestGroup.BuildingArtificial);
            for (int i = 0; i < candidates.Count; i++)
            {
                Thing t = candidates[i];
                if (t.def.surfaceType != SurfaceType.Eat) continue;

                float score = t.Position.DistanceToSquared(mid);
                if (score >= bestScore) continue;
                if (t.Position.DistanceToSquared(a.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
                if (t.Position.DistanceToSquared(b.Position) > MaxTableSearchDist * MaxTableSearchDist) continue;
                if (t.IsForbidden(a) || t.IsForbidden(b)) continue;
                if (!a.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
                if (!b.CanReach(t, PathEndMode.OnCell, Danger.None)) continue;
                if (CountUsableChairs(t, a, b) < 2) continue;

                best = t;
                bestScore = score;
            }
            return best;
        }

        private static int CountUsableChairs(Thing table, Pawn a, Pawn b)
        {
            int n = 0;
            foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(table))
            {
                Building chair = cell.GetEdifice(table.Map);
                if (chair == null || chair.def.building?.isSittable != true) continue;
                if (!a.CanReserve(chair) && !b.CanReserve(chair)) continue;
                n++;
            }
            return n;
        }
    }
    public enum RPR_DateKind { Dine, Drink, Relax, Wander }

    public struct RPR_DateSeat
    {
        public Thing chair;      // null for a bare ground spot
        public IntVec3 cell;
        public LocalTargetInfo AsTarget => chair != null ? (LocalTargetInfo)chair : (LocalTargetInfo)cell;
        public bool IsValid => cell.IsValid;
    }

    public static class RPR_DateUtility
    {
        private const float GatherRadius = 3.9f;
        private const float MaxItemDist  = 40f;
        private const float PainThreshold = 0.3f;
        private const float BleedThreshold = 0.1f;

        private static readonly int NumRadiusCells = GenRadial.NumCellsInRadius(GatherRadius);
        private static readonly List<ThingDef> nurseableDrugs = new List<ThingDef>();

        // ---------- eligibility ----------

        public static bool CanDoActivitiesNow(Pawn a, Pawn b)
        {
            if (a == null || b == null || a == b) return false;
            if (a.Map == null || a.Map != b.Map) return false;
            if (a.GetLord() != null || b.GetLord() != null) return false;
            if (a.mindState?.duty?.def == DutyDefOf.TravelOrLeave) return false;
            if (b.mindState?.duty?.def == DutyDefOf.TravelOrLeave) return false;
            return PawnCanBeInterrupted(a) && PawnCanBeInterrupted(b)
                && PawnHealthyEnough(a)   && PawnHealthyEnough(b);
        }

        public static bool PawnHealthyEnough(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || pawn.Downed || pawn.Suspended) return false;
            if (pawn.Drafted || pawn.InMentalState || pawn.IsBurning()) return false;
            if (pawn.health?.State != PawnHealthState.Mobile) return false;
            if (pawn.health.hediffSet.BleedRateTotal > BleedThreshold) return false;
            if (pawn.health.hediffSet.PainTotal >= PainThreshold) return false;
            if (HealthAIUtility.ShouldSeekMedicalRest(pawn)) return false;
            return true;
        }

        public static bool PawnCanBeInterrupted(Pawn pawn)
        {
            if (pawn.jobs?.curJob is Job cur)
            {
                if (cur.playerForced) return false;
                if (!RelationshipDatabase.InterruptibleJobHashSet.Contains(cur.def.shortHash)) return false;
            }
            return true;
        }

        // ---------- kind selection ----------

        public static IEnumerable<RPR_DateKind> KindsInPreferenceOrder(Pawn a, Pawn b)
        {
            bool hungry = (a.needs?.food?.CurLevelPercentage ?? 1f) < 0.55f || (b.needs?.food?.CurLevelPercentage ?? 1f) < 0.55f;
            bool anyDrinker = CouldNurse(a) || CouldNurse(b);

            var weights = new Dictionary<RPR_DateKind, float>
            {
                { RPR_DateKind.Dine,   hungry ? 8f : 2f },
                { RPR_DateKind.Drink,  anyDrinker ? 3f : 0f },
                { RPR_DateKind.Relax,  3f },
                { RPR_DateKind.Wander, 1.5f },
            };
            // Hook point: traits, opinion, time of day, ideology, weather.

            var pool = weights.Where(kv => kv.Value > 0f).ToList();
            while (pool.Count > 0)
            {
                var picked = pool.RandomElementByWeight(kv => kv.Value);
                pool.Remove(picked);
                yield return picked.Key;
            }
        }

        private static bool CouldNurse(Pawn p) =>
            p.drugs != null && !p.IsTeetotaler()
            && p.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation);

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
                if (d >= bestDist) continue;                          // cheap rejects first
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

        // Lifted from JoyGiver_SocialRelax.TryFindIngestibleToNurse.
        public static bool TryFindDrink(Pawn ingester, IntVec3 center, out Thing drink, out int count)
        {
            drink = null; count = 0;
            if (ingester.IsTeetotaler()) return false;
            if (!ingester.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return false;
            if (!new HistoryEvent(HistoryEventDefOf.IngestedRecreationalDrug,
                    ingester.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo()) return false;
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
                    t => ingester.CanReserve(t) && !t.Fogged() && !t.IsForbidden(ingester));

                if (drink != null)
                {
                    count = Mathf.Min(drink.stackCount, drink.def.ingestible.defaultNumToIngestAtOnce);
                    return true;
                }
            }
            drink = null;
            return false;
        }

        // ---------- job construction ----------

        public static Job MakeSeatedJob(Thing spot, RPR_DateSeat seat, Thing item, int count)
        {
            Job job = JobMaker.MakeJob(DefOfRPR.RPR_DateSeated,
                spot != null && spot.Spawned ? (LocalTargetInfo)spot : LocalTargetInfo.Invalid,
                seat.AsTarget,
                item != null ? (LocalTargetInfo)item : LocalTargetInfo.Invalid);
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
