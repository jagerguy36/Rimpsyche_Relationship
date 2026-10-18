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
        private static List<Thing> tmpCandidates = new List<Thing>();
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
                if (!TryFindTwoBestWatchCells(t, a, b, opt.joyGiver.desireSit, out IntVec3 cA, out IntVec3 cB, out Building charA, out Building chairB)) continue;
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
        public static bool TryFindTwoBestWatchCells(Thing toWatch, Pawn a, Pawn b, bool desireSit, out IntVec3 cellA, out IntVec3 cellB, out Building chairA, out Building chairB)
        {
            //TODO: make sure the two cells are within conversation range
            if (WatchBuildingUtility.TryFindBestWatchCell(toWatch, a, desireSit, out IntVec3 tCellA, out Building tChairA))
            {
                if (TryFindBestWatchCellWithExecption(toWatch, b, tCellA, desireSit, out IntVec3 tCellB, out Building tChairB))
                {
                    cellA = tCellA;
                    cellB = tCellB;
                    chairA = tChairA;
                    chairB = tChairB;
                    return true;
                }
            }
            cellA = cellB = IntVec3.Invalid;
            chairA = chairB = null;
            return false;
        }
        public static bool TryFindBestWatchCellWithExecption(Thing toWatch, Pawn pawn, IntVec3 exception, bool desireSit, out IntVec3 result, out Building chair)
        {
            Map pawnMap = pawn.Map;
            List<int> list = WatchBuildingUtility.CalculateAllowedDirections(toWatch.def, toWatch.Rotation);
            list.Shuffle();
            IntVec3 intVec = IntVec3.Invalid;
            for (int i = 0; i < list.Count; i++)
            {
                CellRect watchCellRect = WatchBuildingUtility.GetWatchCellRect(toWatch.def, toWatch.Position, toWatch.Rotation, list[i]);
                IntVec3 centerCell = watchCellRect.CenterCell;
                int num = watchCellRect.Area * 4;
                for (int j = 0; j < num; j++)
                {
                    IntVec3 intVec2 = centerCell + GenRadial.RadialPattern[j];
                    if (intVec2 == exception || !watchCellRect.Contains(intVec2))
                    {
                        continue;
                    }
                    bool flag = false;
                    Building building = null;
                    if (WatchBuildingUtility.EverPossibleToWatchFrom(intVec2, toWatch.Position, toWatch.Map, bedAllowed: false, toWatch.def) && !intVec2.IsForbidden(pawn) && pawn.CanReserveSittableOrSpot(intVec2) && pawnMap.pawnDestinationReservationManager.CanReserve(intVec2, pawn))
                    {
                        if (desireSit)
                        {
                            building = intVec2.GetEdifice(pawnMap);
                            if (building != null && building.def.building.isSittable && pawn.CanReserve(building))
                            {
                                flag = true;
                            }
                        }
                        else
                        {
                            flag = true;
                        }
                    }
                    if (flag)
                    {
                        if (!desireSit || !(building.Rotation != new Rot4(list[i]).Opposite))
                        {
                            result = intVec2;
                            chair = building;
                            return true;
                        }
                        intVec = intVec2;
                    }
                }
            }
            if (intVec.IsValid)
            {
                result = intVec;
                chair = intVec.GetEdifice(pawnMap);
                return true;
            }
            result = IntVec3.Invalid;
            chair = null;
            return false;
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