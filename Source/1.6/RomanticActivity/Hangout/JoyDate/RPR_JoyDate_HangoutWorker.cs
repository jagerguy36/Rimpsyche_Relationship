using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JoyDate_HangoutWorker : RPR_HangoutWorker
    {
        private enum JoyGiverKind
        {
            WatchBuilding,
            BuildingSitAdjacent,
            ViweArt,
            Billiard
        }
        private readonly struct Option(JoyGiverDef jg, JobDef j, JoyGiverKind k)
        {
            public readonly JoyGiverDef joyGiver = jg; //Original JoyGiverDef
            public readonly JobDef job = j;
            public readonly JoyGiverKind kind = k;
        }
        private static readonly List<Option> Options =
        [
            new( DefOfRPR.Play_Hoopstone, DefOfRPR.RPR_HoopstoneTogether, JoyGiverKind.WatchBuilding),
            new( DefOfRPR.Play_Horseshoes, DefOfRPR.RPR_HorseshoesTogether, JoyGiverKind.WatchBuilding),
            new( DefOfRPR.Play_GameOfUr, DefOfRPR.RPR_GameOfUrTogether, JoyGiverKind.BuildingSitAdjacent),
            new( JoyGiverDefOf.Play_Chess, DefOfRPR.RPR_ChessTogether, JoyGiverKind.BuildingSitAdjacent),
            new( JoyGiverDefOf.Play_Poker, DefOfRPR.RPR_PokerTogether, JoyGiverKind.BuildingSitAdjacent),
            new( DefOfRPR.Play_Billiards, DefOfRPR.RPR_BilliardsTogether, JoyGiverKind.Billiard),
        ];
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            if (initiator.needs.joy.CurLevel >= 0.80f || recipient.needs.joy.CurLevel >= 0.80f) return 0f;
            return 1f;
        }

        private const float MaxSearchDist = 40f;
        private static readonly List<IntVec3> tmpCells = new List<IntVec3>();

        public override bool TryExecute(Pawn initiator, Pawn recipient, bool isRomantic = false)
        {
            Log.Message("execute called");
            if (!initiator.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return false;
            Log.Message("initiator capacities passed");
            if (!recipient.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return false;
            Log.Message("recipient capacities passed");
            return TryStartDate(initiator, recipient, isRomantic);
        }
        private static bool TryStartDate(Pawn a, Pawn b, bool isRomantic)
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
                if (aTolerances?.BoredOf(joyGiverDef.joyKind) == true || bTolerances?.BoredOf(joyGiverDef.joyKind) == true || !joyGiverDef.Worker.CanBeGivenTo(a) || !joyGiverDef.Worker.CanBeGivenTo(a))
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
                    aDriver.isRomantic = isRomantic;
                    //bDriver
                    bDriver.isRomantic = isRomantic;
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
            return (null, null);
        }
        private static readonly List<Thing> tmpCandidates = [];
        private static (Job, Job) TryGiveTwoJobsWatchBuilding(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);
            Thing bestBuilding = null;
            IntVec3 seatA = IntVec3.Invalid, seatB = IntVec3.Invalid;
            float bestScore = float.MaxValue;

            tmpCandidates.Clear();
            for (int i = 0; i < opt.joyGiver.thingDefs.Count; i++)
            {
                tmpCandidates.AddRange(map.listerThings.ThingsOfDef(opt.joyGiver.thingDefs[i]));
            }
            if (tmpCandidates.Count == 0) return (null, null);
            for (int i = 0; i < tmpCandidates.Count; i++)
            {
                Thing t = tmpCandidates[i];
                float score = t.Position.DistanceToSquared(mid);
                if (score >= bestScore) continue;
                if (!BothCanInteractWith(t, opt, a, b)) continue;
                if (!TryFindTwoBestWatchCells(t, a, b, opt.joyGiver.desireSit, out IntVec3 cA, out Building charA, out IntVec3 cB, out Building chairB)) continue;
                bestBuilding = t; seatA = cA; seatB = cB; bestScore = score;
            }
            tmpCandidates.Clear();
            if (!seatA.IsValid || !seatB.IsValid) return (null, null);
            Log.Message($"TryGiveTwoJobsBuildingSitAdjacent assigning job: {opt.job.defName}. seatA: {seatA} | seatB: {seatB}");
            Job jobA = JobMaker.MakeJob(opt.job, b, seatA, bestBuilding);
            Job jobB = JobMaker.MakeJob(opt.job, a, seatB, bestBuilding);
            return (jobA, jobB);
        }
        private static (Job, Job) TryGiveTwoJobsBuildingSitAdjacent(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);
            Thing bestBuilding = null;
            IntVec3 seatA = IntVec3.Invalid, seatB = IntVec3.Invalid;
            float bestScore = float.MaxValue;

            tmpCandidates.Clear();
            for (int i = 0; i < opt.joyGiver.thingDefs.Count; i++)
            {
                tmpCandidates.AddRange(map.listerThings.ThingsOfDef(opt.joyGiver.thingDefs[i]));
            }
            if (tmpCandidates.Count == 0) return (null, null);
            for (int i = 0; i < tmpCandidates.Count; i++)
            {
                Thing t = tmpCandidates[i];
                float score = t.Position.DistanceToSquared(mid);
                if (score >= bestScore) continue;
                if (!BothCanInteractWith(t, opt, a, b)) continue;
                if (!TryFindTwoSeats(t, a, b, opt.joyGiver.requireChair, out IntVec3 cA, out IntVec3 cB)) continue;
                bestBuilding = t; seatA = cA; seatB = cB; bestScore = score;
            }
            tmpCandidates.Clear();
            if (!seatA.IsValid || !seatB.IsValid) return (null, null);
            Log.Message($"TryGiveTwoJobsBuildingSitAdjacent assigning job: {opt.job.defName}. seatA: {seatA} | seatB: {seatB}");
            Job jobA = JobMaker.MakeJob(opt.job, b, seatA, bestBuilding);
            Job jobB = JobMaker.MakeJob(opt.job, a, seatB, bestBuilding);
            return (jobA, jobB);
        }
        private static (Job, Job) TryGiveTwoJobsBilliards(Option opt, Pawn a, Pawn b)
        {
            Map map = a.Map;
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);
            Thing bestBuilding = null;
            IntVec3 spotA = IntVec3.Invalid, spotB = IntVec3.Invalid;
            float bestScore = float.MaxValue;

            tmpCandidates.Clear();
            for (int i = 0; i < opt.joyGiver.thingDefs.Count; i++)
            {
                tmpCandidates.AddRange(map.listerThings.ThingsOfDef(opt.joyGiver.thingDefs[i]));
            }
            if (tmpCandidates.Count == 0) return (null, null);
            for (int i = 0; i < tmpCandidates.Count; i++)
            {
                Thing t = tmpCandidates[i];
                float score = t.Position.DistanceToSquared(mid);
                if (score >= bestScore) continue;
                if (!BothCanInteractWith(t, opt, a, b)) continue;
                if (!JoyGiver_PlayBilliards.ThingHasStandableSpaceOnAllSides(t)) continue;
                bestBuilding = t; bestScore = score;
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

                        spotA = cellA;
                        spotB = cellB;
                        break;
                    }

                    if (spotA.IsValid)
                        break;
                }
            }
            tmpCandidates.Clear();
            if (!spotA.IsValid || !spotB.IsValid) return (null, null);
            Job jobA = JobMaker.MakeJob(opt.job, b, spotA, bestBuilding);
            Job jobB = JobMaker.MakeJob(opt.job, a, spotB, bestBuilding);
            return (jobA, jobB);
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
            cellA = cellB = IntVec3.Invalid;
            tmpCells.Clear();
            tmpCells.AddRange(GenAdjFast.AdjacentCellsCardinal(building));
            tmpCells.Shuffle();

            Building edificeA = null;
            //pass 0 strictly looks for chair
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < tmpCells.Count; i++)
                {
                    IntVec3 cell = tmpCells[i];
                    if (cell == cellA) continue;
                    if (cell.IsForbidden(a) && cell.IsForbidden(b)) continue;
                    if (cell.Fogged(building.Map)) continue;

                    Building edifice = cell.GetEdifice(building.Map);
                    if (pass == 0 && (edifice == null || !edifice.def.building.isSittable)) continue;
                    if (edifice != null && edifice.TryGetComp<CompAssignableToPawn_Throne>() != null) continue;

                    if (!cellA.IsValid)
                    {
                        if (cell.IsForbidden(a) || cell.VacuumConcernTo(a)) continue;
                        if (!a.CanReserveSittableOrSpot(cell)) continue;
                        if (!a.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;
                        cellA = cell; edificeA = edifice;
                        continue;
                    }

                    // A non-multiSittable edifice resolves to one reservation regardless of cell.
                    if (edifice != null && edifice == edificeA && !edifice.def.building.multiSittable) continue;
                    if (cell.IsForbidden(b) || cell.VacuumConcernTo(b)) continue;
                    if (!b.CanReserveSittableOrSpot(cell)) continue;
                    if (!b.CanReach(cell, PathEndMode.OnCell, Danger.Deadly)) continue;

                    cellB = cell;
                    return true;
                }
                if (requireChair) break;
            }
            cellA = cellB = IntVec3.Invalid;
            return false;
        }
    }
}