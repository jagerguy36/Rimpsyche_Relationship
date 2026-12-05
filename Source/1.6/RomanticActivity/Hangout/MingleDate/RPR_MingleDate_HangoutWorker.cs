using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_MingleDate_HangoutWorker : RPR_HangoutWorker
    {
        private const float MaxSpotDist = 40f;
        public const float WanderRadius = 4f;

        // Never chosen on its own — only reached as a raincheck's last resort.
        public override float SelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 0f;
        }

        public override bool TryExecute(Pawn initiator, Pawn recipient, bool isRomantic = false)
        {
            return TryStartMingle(initiator, recipient, isRomantic);
        }
        public static bool TryStartMingle(Pawn a, Pawn b, bool isRomantic)
        {
            Log.Message("TryStartMingle called");
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);

            if (!TryFindGatherSpotCells(a, b, mid, out IntVec3 center, out IntVec3 cellA, out IntVec3 cellB)
                && !TryFindFallbackCells(a, b, mid, out center, out cellA, out cellB))
                return false;

            var jobDef = DefOfRPR.RPR_MingleTogether;

            Job jobA = JobMaker.MakeJob(jobDef, b, cellA, center);
            Job jobB = JobMaker.MakeJob(jobDef, a, cellB, center);

            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            if (a.jobs.curDriver is not RPR_MingleTogether_JobDriver aDriver) return false;
            if (b.jobs.curDriver is not RPR_MingleTogether_JobDriver bDriver) return false;
            HangoutKind hangoutKind = !isRomantic ? HangoutKind.Friendly : RPR_InteractionUtility.IsDatingOrCommitted(a, b) ? HangoutKind.Date : HangoutKind.Sweet;
            //aDriver
            aDriver.hangoutKind = hangoutKind;
            aDriver.isInitiator = true;
            //bDriver
            bDriver.hangoutKind = hangoutKind;
            return true;
        }
        private static readonly List<IntVec3> tmpSpots = [];
        public static bool TryFindGatherSpotCells(Pawn a, Pawn b, IntVec3 mid, out IntVec3 root, out IntVec3 cellA, out IntVec3 cellB)
        {
            root = cellA = cellB = IntVec3.Invalid;
            Map map = a.Map;

            tmpSpots.Clear();
            var spots = map.gatherSpotLister.activeSpots;
            for (int i = 0; i < spots.Count; i++)
            {
                Thing t = spots[i].parent;
                IntVec3 p = t.Position;
                if (t.Position.DistanceToSquared(mid) > MaxSpotDist * MaxSpotDist) continue;
                if (t.IsForbidden(a) || !a.CanReach(p, PathEndMode.Touch, Danger.None)) continue;
                if (t.IsForbidden(b) || !b.CanReach(p, PathEndMode.Touch, Danger.None)) continue;
                tmpSpots.Add(p);
            }
            tmpSpots.SortBy(p => p.DistanceToSquared(mid));

            for (int i = 0; i < tmpSpots.Count; i++)
            {
                if (TryFindPairCells(tmpSpots[i], a, b, out cellA, out cellB))
                {
                    root = tmpSpots[i];
                    a.Map.debugDrawer.FlashCell(root, 0.25f, "Gatherspot found");
                    return true;
                }
            }
            Log.Message("Finding gather spot failed");
            return false;
        }
        public static bool TryFindPairCells(IntVec3 wanderRoot, Pawn a, Pawn b, out IntVec3 cellA, out IntVec3 cellB)
        {
            cellA = IntVec3.Invalid;
            cellB = IntVec3.Invalid;
            IntVec3 firstCell = RCellFinder.RandomWanderDestFor(a, wanderRoot, WanderRadius, WanderRoomUtility.IsValidWanderDest, PawnUtility.ResolveMaxDanger(a, Danger.None));
            if (!firstCell.IsValid) return false;
            IntVec3 secondCell = RCellFinder.RandomWanderDestFor(b, wanderRoot, WanderRadius, (pawn, loc, root) => loc != firstCell && WanderRoomUtility.IsValidWanderDest(pawn, loc, root), PawnUtility.ResolveMaxDanger(b, Danger.None));
            if (!secondCell.IsValid) return false;
            cellA = firstCell;
            cellB = secondCell;
            return true;
        }
        public static bool TryFindFallbackCells(Pawn a, Pawn b, IntVec3 mid, out IntVec3 root, out IntVec3 cellA, out IntVec3 cellB)
        {
            root = cellA = cellB = IntVec3.Invalid;
            var fallbackRoot = BestCloseWanderRootForTwo(mid, a, b);
            if (fallbackRoot != IntVec3.Invalid && TryFindPairCells(fallbackRoot, a, b, out cellA, out cellB))
            {
                a.Map.debugDrawer.FlashCell(fallbackRoot, 0.25f, "FallbackCenter");
                root = fallbackRoot;
                return true;
            }
            return false;
        }
        public static IntVec3 BestCloseWanderRootForTwo(IntVec3 trueWanderRoot, Pawn a, Pawn b)
        {
            var map = a.Map;
            for (int i = 0; i < 50; i++)
            {
                IntVec3 intVec = ((i >= 8) ? (trueWanderRoot + GenRadial.RadialPattern[i - 8 + 1] * 7) : (trueWanderRoot + GenRadial.RadialPattern[i]));
                if (intVec.InBounds(map) &&
                    intVec.WalkableBy(map, a) &&
                    intVec.WalkableBy(map, b) &&
                    a.CanReach(intVec, PathEndMode.OnCell, Danger.Some) &&
                    b.CanReach(intVec, PathEndMode.OnCell, Danger.Some))
                {
                    return intVec;
                }
            }
            return IntVec3.Invalid;
        }
        public static IntVec3 GetExactWanderDest(Pawn pawn, IntVec3 wanderRoot)
        {
            return RCellFinder.RandomWanderDestFor(pawn, wanderRoot, WanderRadius, WanderRoomUtility.IsValidWanderDest, PawnUtility.ResolveMaxDanger(pawn, Danger.None));
        }
    }
}