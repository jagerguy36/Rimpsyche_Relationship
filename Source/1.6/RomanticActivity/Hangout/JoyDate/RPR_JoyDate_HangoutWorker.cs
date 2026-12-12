using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JoyDate_HangoutWorker : RPR_HangoutWorker
    {
        public enum JoyGiverKind
        {
            WatchBuilding,
            BuildingSitAdjacent,
            ViweArt,
            Billiard,
            Skygaze
        }
        public readonly struct Option(JoyGiverDef jg, JobDef j, JoyGiverKind k)
        {
            public readonly JoyGiverDef joyGiver = jg; //Original JoyGiverDef
            public readonly JobDef job = j;
            public readonly JoyGiverKind kind = k;
        }
        public static readonly List<Option> Options =
        [
            new( DefOfRPR.Play_Hoopstone, DefOfRPR.RPR_HoopstoneTogether, JoyGiverKind.WatchBuilding),
            new( DefOfRPR.Play_Horseshoes, DefOfRPR.RPR_HorseshoesTogether, JoyGiverKind.WatchBuilding),
            new( DefOfRPR.Play_GameOfUr, DefOfRPR.RPR_GameOfUrTogether, JoyGiverKind.BuildingSitAdjacent),
            new( JoyGiverDefOf.Play_Chess, DefOfRPR.RPR_ChessTogether, JoyGiverKind.BuildingSitAdjacent),
            new( JoyGiverDefOf.Play_Poker, DefOfRPR.RPR_PokerTogether, JoyGiverKind.BuildingSitAdjacent),
            new( DefOfRPR.Play_Billiards, DefOfRPR.RPR_BilliardsTogether, JoyGiverKind.Billiard),
            new( DefOfRPR.Skygaze, DefOfRPR.RPR_SkygazeTogether, JoyGiverKind.Skygaze),
            new( DefOfRPR.WatchTelevision, DefOfRPR.RPR_WatchTelevisionTogether, JoyGiverKind.WatchBuilding),
        ];
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            Need_Joy initJoy = initiator.needs.joy;
            Need_Joy reciJoy = recipient.needs.joy;
            if (initJoy == null || reciJoy == null) return 0f;
            if (initJoy.CurLevel >= 0.80f || reciJoy.CurLevel >= 0.80f) return 0.1f;
            return 1f;
        }

        private const float MaxSearchDist = 40f;
        private static readonly List<IntVec3> tmpCells = new List<IntVec3>();

        public override bool TryExecute(Pawn initiator, Pawn recipient, HangoutKind hangoutKind)
        {
            Log.Message("execute called");
            return TryStartDate(initiator, recipient, hangoutKind);
        }
        private static bool TryStartDate(Pawn a, Pawn b, HangoutKind hangoutKind)
        {
            var joyGiverChances = new DefMap<JoyGiverDef, float>();
            JoyToleranceSet aTolerances = a.needs?.joy?.tolerances;
            JoyToleranceSet bTolerances = b.needs?.joy?.tolerances;
            for (int o = 0; o < Options.Count; o++)
            {
                Option opt = Options[o];
                Log.Message($"consider option: {opt.joyGiver.defName}");
                JoyGiverDef joyGiverDef = opt.joyGiver;
                joyGiverChances[joyGiverDef] = 0f;
                if (aTolerances?.BoredOf(joyGiverDef.joyKind) == true || bTolerances?.BoredOf(joyGiverDef.joyKind) == true || !joyGiverDef.Worker.CanBeGivenTo(a) || !joyGiverDef.Worker.CanBeGivenTo(b))
                {
                    Log.Message($"bored");
                    continue;
                }
                float num = 0f;
                if (aTolerances != null)
                    num += aTolerances[joyGiverDef.joyKind];
                if (bTolerances != null)
                    num += bTolerances[joyGiverDef.joyKind];
                num *= 0.5f;
                float JoyMult = Mathf.Pow(1f - num, 5f);
                JoyMult = Mathf.Max(0.001f, JoyMult);
                joyGiverChances[joyGiverDef] = (joyGiverDef.Worker.GetChance(a) + joyGiverDef.Worker.GetChance(b)) * JoyMult;
            }
            for (int j = 0; j < joyGiverChances.Count; j++)
            {
                if (!Options.TryRandomElementByWeight(o => joyGiverChances[o.joyGiver], out var result))
                {
                    break;
                }
                Log.Message($"loop TryMakeJoyJobsForTwoPawns trying: {result.joyGiver.defName}");
                (Job jobA, Job jobB) = TryMakeJoyJobsForTwoPawns(result, a, b);
                if (jobA != null)
                {
                    Log.Message($"Job starts: {jobA.def.defName}");
                    a.jobs.StartJob(jobA, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
                    b.jobs.StartJob(jobB, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
                    if (a.jobs.curDriver is not RPR_JoyDate_JobDriver aDriver) return false;
                    if (b.jobs.curDriver is not RPR_JoyDate_JobDriver bDriver) return false;
                    Log.Message($"got past driver check");
                    //aDriver
                    aDriver.hangoutKind = hangoutKind;
                    aDriver.isInitiator = true;
                    //bDriver
                    bDriver.hangoutKind = hangoutKind;
                    RPR_InteractionUtility.SendHangoutMessage(a, b, hangoutKind);
                    return true;
                }
                joyGiverChances[result.joyGiver] = 0f;
            }
            return false;
        }
        private static (Job, Job) TryMakeJoyJobsForTwoPawns(Option opt, Pawn a, Pawn b)
        {
            if (opt.kind == JoyGiverKind.WatchBuilding) return TryGiveTwoJobsWatchBuilding(opt, a, b);
            if (opt.kind == JoyGiverKind.BuildingSitAdjacent) return TryGiveTwoJobsBuildingSitAdjacent(opt, a, b);
            if (opt.kind == JoyGiverKind.Billiard) return TryGiveTwoJobsBilliards(opt, a, b);
            if (opt.kind == JoyGiverKind.Skygaze) return TryGiveTwoJobsSkygaze(opt, a, b);
            return (null, null);
        }
        private static readonly List<Thing> tmpCandidates = [];
        private static (Job, Job) TryGiveTwoJobsWatchBuilding(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);

            tmpCandidates.Clear();
            for (int i = 0; i < opt.joyGiver.thingDefs.Count; i++)
            {
                tmpCandidates.AddRange(map.listerThings.ThingsOfDef(opt.joyGiver.thingDefs[i]));
            }
            tmpCandidates.SortBy(t => t.Position.DistanceToSquared(mid));
            for (int i = 0; i < tmpCandidates.Count; i++)
            {
                Thing t = tmpCandidates[i];
                if (!BothCanInteractWith(t, opt, a, b)) continue;
                if (!TryFindTwoBestWatchCells(t, a, b, opt.joyGiver.desireSit, out IntVec3 seatA, out Building chairA, out IntVec3 seatB, out Building chairB)) continue;
                tmpCandidates.Clear();
                Log.Message($"TryGiveTwoJobsWatchBuilding assigning job: {opt.job.defName}. seatA: {seatA} | seatB: {seatB}");
                Job jobA = JobMaker.MakeJob(opt.job, b, seatA, t);
                Job jobB = JobMaker.MakeJob(opt.job, a, seatB, t);
                return (jobA, jobB);
            }
            tmpCandidates.Clear();
            return (null, null);
        }
        private static (Job, Job) TryGiveTwoJobsBuildingSitAdjacent(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);

            tmpCandidates.Clear();
            for (int i = 0; i < opt.joyGiver.thingDefs.Count; i++)
            {
                tmpCandidates.AddRange(map.listerThings.ThingsOfDef(opt.joyGiver.thingDefs[i]));
            }
            tmpCandidates.SortBy(t => t.Position.DistanceToSquared(mid));
            for (int i = 0; i < tmpCandidates.Count; i++)
            {
                Thing t = tmpCandidates[i];
                if (!BothCanInteractWith(t, opt, a, b)) continue;
                if (!TryFindTwoSeats(t, a, b, opt.joyGiver.requireChair, out IntVec3 seatA, out IntVec3 seatB)) continue;
                tmpCandidates.Clear();
                Log.Message($"TryGiveTwoJobsBuildingSitAdjacent assigning job: {opt.job.defName}. seatA: {seatA} | seatB: {seatB}");
                Job jobA = JobMaker.MakeJob(opt.job, b, seatA, t);
                Job jobB = JobMaker.MakeJob(opt.job, a, seatB, t);
                return (jobA, jobB);
            }
            tmpCandidates.Clear();
            return (null, null);
        }
        private static (Job, Job) TryGiveTwoJobsBilliards(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);

            tmpCandidates.Clear();
            for (int i = 0; i < opt.joyGiver.thingDefs.Count; i++)
            {
                tmpCandidates.AddRange(map.listerThings.ThingsOfDef(opt.joyGiver.thingDefs[i]));
            }
            tmpCandidates.SortBy(t => t.Position.DistanceToSquared(mid));
            for (int i = 0; i < tmpCandidates.Count; i++)
            {
                Thing t = tmpCandidates[i];
                if (!BothCanInteractWith(t, opt, a, b)) continue;
                if (!JoyGiver_PlayBilliards.ThingHasStandableSpaceOnAllSides(t)) continue;
                List<IntVec3> cells = GenAdj.CellsAdjacent8Way(t).InRandomOrder().ToList();
                foreach (IntVec3 cellA in cells)
                {
                    if (!cellA.Standable(map)) continue;
                    if (!a.CanReserve(cellA)) continue;
                    if (!a.CanReach(cellA, PathEndMode.OnCell, Danger.Deadly)) continue;

                    foreach (IntVec3 cellB in cells)
                    {
                        if (cellB == cellA) continue;
                        if (!cellB.Standable(map)) continue;
                        if (!b.CanReserve(cellB)) continue;
                        if (!b.CanReach(cellB, PathEndMode.OnCell, Danger.Deadly)) continue;

                        tmpCandidates.Clear();
                        Job jobA = JobMaker.MakeJob(opt.job, b, cellA, t);
                        Job jobB = JobMaker.MakeJob(opt.job, a, cellB, t);
                        return (jobA, jobB);
                    }
                }
            }
            tmpCandidates.Clear();
            return (null, null);
        }
        private static readonly IntVec3[] SkygazeSideOffsets = [IntVec3.East, IntVec3.West];
        private static (Job, Job) TryGiveTwoJobsSkygaze(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            //JoyGiver_Skygaze.TryGiveJob conditions
            WeatherDef weather = map.weatherManager.curWeather;
            if (weather.rainRate > 0.1f || weather.preventSkygaze) return (null, null);
            if (ModsConfig.AnomalyActive && map.gameConditionManager.ConditionIsActive(GameConditionDefOf.UnnaturalDarkness)) return (null, null);
            if (!JoyUtility.EnjoyableOutsideNow(a) || !JoyUtility.EnjoyableOutsideNow(b)) return (null, null);

            Region root = a.GetRegion();
            if (root == null) return (null, null);
            IntVec3 cellB = IntVec3.Invalid;
            Predicate<IntVec3> cellValidator = c => IsGoodSkygazeCell(c, a, map) && TryFindSkygazePartnerCell(c, b, map, out cellB);
            Predicate<Region> regionValidator = r => r.Room.PsychologicallyOutdoors && !r.IsForbiddenEntirely(a) && !r.IsForbiddenEntirely(b) && b.CanReach(r.AnyCell, PathEndMode.OnCell, Danger.Deadly) && r.TryFindRandomCellInRegionUnforbidden(a, cellValidator, out _);
            TraverseParms traverseParms = TraverseParms.For(a);
            if (!CellFinder.TryFindClosestRegionWith(root, traverseParms, regionValidator, 45, out Region closest)) return (null, null);
            Region chosen = CellFinder.RandomRegionNear(closest, 14, traverseParms, regionValidator, a);
            if (!chosen.TryFindRandomCellInRegionUnforbidden(a, cellValidator, out IntVec3 cellA)) return (null, null);

            Log.Message($"TryGiveTwoJobsSkygaze assigning job: {opt.job.defName}. cellA: {cellA} | cellB: {cellB}");
            Job jobA = JobMaker.MakeJob(opt.job, b, cellA);
            Job jobB = JobMaker.MakeJob(opt.job, a, cellB);
            return (jobA, jobB);
        }
        private static bool IsGoodSkygazeCell(IntVec3 c, Pawn pawn, Map map)
        {
            if (c.Roofed(map) || c.Fogged(map)) return false;
            if (c.GetTerrain(map)?.avoidWander ?? false) return false; //avoid lying in water, marsh or mud
            if (!RCellFinder.IsGoodDestinationFor(c, pawn, careAboutDanger: true)) return false;
            if (!pawn.CanReserveSittableOrSpot(c)) return false;
            return map.pawnDestinationReservationManager.CanReserve(c, pawn);
        }
        private static bool TryFindSkygazePartnerCell(IntVec3 c, Pawn b, Map map, out IntVec3 partnerCell)
        {
            Room room = c.GetRoom(map);
            int first = Rand.Bool ? 0 : 1; //either side
            for (int k = 0; k < SkygazeSideOffsets.Length; k++)
            {
                IntVec3 n = c + SkygazeSideOffsets[(first + k) % SkygazeSideOffsets.Length];
                if (!n.InBounds(map)) continue;
                if (n.GetRoom(map) != room) continue;
                if (!IsGoodSkygazeCell(n, b, map)) continue;
                partnerCell = n;
                return true;
            }
            partnerCell = IntVec3.Invalid;
            return false;
        }

        private static bool BothCanClaimSlot(Pawn a, Pawn b, Thing building, JobDef jobDef)
        {
            int max = jobDef.joyMaxParticipants;
            if (!a.CanReserve(building, max, 0)) return false;

            Job scratch = JobMaker.MakeJob(jobDef, building);
            bool held = false;
            try
            {
                held = a.Map.reservationManager.Reserve(a, scratch, building, max, 0, null, errorOnFailed: false);
                return b.CanReserve(building, max, 0);
            }
            finally
            {
                if (held) a.Map.reservationManager.Release(building, a, scratch);
            }
        }
        private static bool BothCanInteractWith(Thing t, Option opt, Pawn a, Pawn b)
        {
            if (t.Position.DistanceToSquared(a.Position) > MaxSearchDist * MaxSearchDist) return false;
            if (t.Position.DistanceToSquared(b.Position) > MaxSearchDist * MaxSearchDist) return false;
            if (t.IsForbidden(a) || t.IsForbidden(b) || t.Fogged()) return false;
            if (!t.IsSociallyProper(a) || !t.IsSociallyProper(b)) return false;
            if (!a.CanReach(t, PathEndMode.Touch, Danger.None)) return false;
            if (!b.CanReach(t, PathEndMode.Touch, Danger.None)) return false;
            CompPowerTrader compPowerTrader = t.TryGetComp<CompPowerTrader>();
            if (compPowerTrader != null && !compPowerTrader.PowerOn) return false;
            if (opt.joyGiver.unroofedOnly && t.Position.Roofed(t.Map)) return false;
            if (!BothCanClaimSlot(a, b, t, opt.job)) return false;
            return true;
        }
        private struct Candidate
        {
            public IntVec3 cell;
            public Building chair;
            public int rank;
        }
        private const int FallbackPenalty = 100000;
        private static readonly List<int> tmpDirections = [];
        private static readonly List<Candidate> tmpA = [];
        private static readonly List<Candidate> tmpB = [];
        private static readonly List<Candidate> tmpFallback = [];
        public static bool TryFindTwoBestWatchCells(Thing toWatch, Pawn a, Pawn b, bool desireSit, out IntVec3 cellA, out Building chairA, out IntVec3 cellB, out Building chairB)
        {
            cellA = cellB = IntVec3.Invalid;
            chairA = chairB = null;
            tmpDirections.Clear();
            tmpDirections.AddRange(WatchBuildingUtility.CalculateAllowedDirections(toWatch.def, toWatch.Rotation));
            tmpDirections.Shuffle();

            CollectCandidates(toWatch, a, desireSit, tmpA);
            if (tmpA.Count == 0) return false;
            CollectCandidates(toWatch, b, desireSit, tmpB);
            if (tmpB.Count == 0) return false;

            Map map = a.Map;
            int bestSum = int.MaxValue, bestI = -1, bestJ = -1;

            for (int i = 0; i < tmpA.Count && tmpA[i].rank < bestSum; i++)
            {
                for (int j = 0; j < tmpB.Count && tmpA[i].rank + tmpB[j].rank < bestSum; j++)
                {
                    if (!IsCompatiblePair(tmpA[i], tmpB[j], map)) continue;
                    bestSum = tmpA[i].rank + tmpB[j].rank;
                    bestI = i;
                    bestJ = j;
                    break;
                }
            }

            if (bestI < 0) return false;
            cellA = tmpA[bestI].cell;
            chairA = tmpA[bestI].chair;
            cellB = tmpB[bestJ].cell;
            chairB = tmpB[bestJ].chair;
            return true;
        }
        private static void CollectCandidates(Thing toWatch, Pawn pawn, bool desireSit, List<Candidate> output)
        {
            output.Clear();
            tmpFallback.Clear();
            Map map = pawn.Map;
            int order = 0;

            for (int d = 0; d < tmpDirections.Count; d++)
            {
                CellRect rect = WatchBuildingUtility.GetWatchCellRect(toWatch.def, toWatch.Position, toWatch.Rotation, tmpDirections[d]);
                IntVec3 center = rect.CenterCell;
                Rot4 facing = new Rot4(tmpDirections[d]);
                int num = rect.Area * 4;

                for (int r = 0; r < num; r++)
                {
                    IntVec3 c = center + GenRadial.RadialPattern[r];
                    if (!rect.Contains(c)) continue;
                    if (!IsValidWatchCell(c, toWatch, pawn, map, desireSit, out Building chair)) continue;

                    var candidate = new Candidate { cell = c, chair = chair, rank = order++ };
                    if (desireSit && chair.Rotation != facing.Opposite)
                    {
                        candidate.rank += FallbackPenalty;
                        tmpFallback.Add(candidate);
                    }
                    else
                    {
                        output.Add(candidate);
                    }
                }
            }
            output.AddRange(tmpFallback);   // keeps the list sorted by rank
        }
        private static bool IsValidWatchCell(IntVec3 c, Thing toWatch, Pawn pawn, Map map, bool desireSit, out Building chair)
        {
            chair = null;
            if (!WatchBuildingUtility.EverPossibleToWatchFrom(c, toWatch.Position, map, bedAllowed: false, toWatch.def)) return false;
            if (c.IsForbidden(pawn)) return false;
            if (!pawn.CanReserveSittableOrSpot(c)) return false;
            if (!map.pawnDestinationReservationManager.CanReserve(c, pawn)) return false;
            if (!desireSit) return true;

            chair = c.GetEdifice(map);
            return chair != null && chair.def.building.isSittable && pawn.CanReserve(chair);
        }
        private static bool IsCompatiblePair(Candidate x, Candidate y, Map map)
        {
            if (x.cell == y.cell) return false;
            if (x.chair != null && x.chair == y.chair && !x.chair.def.building.multiSittable) return false;
            return SocialInteractionUtility.IsGoodPositionForInteraction(x.cell, y.cell, map);
        }
        private static bool TryFindTwoSeats(Thing building, Pawn a, Pawn b, bool requireChair, out IntVec3 cellA, out IntVec3 cellB)
        {
            Map map = building.Map;
            cellA = cellB = IntVec3.Invalid;
            int bestChairs = -1;
            tmpCells.Clear();
            foreach (IntVec3 c in GenAdjFast.AdjacentCellsCardinal(building))
                if (c.InBounds(map)) tmpCells.Add(c);
            tmpCells.Shuffle();

            for (int i = 0; i < tmpCells.Count; i++)
            {
                IntVec3 ca = tmpCells[i];
                // Whoever sits on the building's interaction cell would block the other's reservation of the building.
                if (building.def.hasInteractionCell && ca == building.InteractionCell) continue;
                if (ca.Fogged(map)) continue;
                Building edA = ca.GetEdifice(map);
                if (edA != null && edA.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;
                bool chairA = edA != null && edA.def.building.isSittable;
                if (requireChair && !chairA) continue;
                if (ca.IsForbidden(a) || ca.VacuumConcernTo(a)) continue;
                if (!a.CanReserveSittableOrSpot(ca)) continue;
                if (!a.CanReach(ca, PathEndMode.OnCell, Danger.Deadly)) continue;

                for (int j = 0; j < tmpCells.Count; j++)
                {
                    if (j == i) continue;
                    IntVec3 cb = tmpCells[j];
                    if (building.def.hasInteractionCell && cb == building.InteractionCell) continue;
                    if (cb.Fogged(map)) continue;
                    Building edB = cb.GetEdifice(map);
                    if (edB != null && edB.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;
                    bool chairB = edB != null && edB.def.building.isSittable;
                    if (requireChair && !chairB) continue;
                    int chairs = (chairA ? 1 : 0) + (chairB ? 1 : 0);
                    if (chairs <= bestChairs) continue; // can't beat the pair we already have
                    // A non-multiSittable edifice resolves to one reservation regardless of cell.
                    if (edB != null && edB == edA && !edB.def.building.multiSittable) continue;
                    if (cb.IsForbidden(b) || cb.VacuumConcernTo(b)) continue;
                    if (!b.CanReserveSittableOrSpot(cb)) continue;
                    if (!b.CanReach(cb, PathEndMode.OnCell, Danger.Deadly)) continue;
                    cellA = ca; cellB = cb; bestChairs = chairs;
                    if (chairs == 2) return true;
                }
            }
            return bestChairs >= 0;
        }
    }
}