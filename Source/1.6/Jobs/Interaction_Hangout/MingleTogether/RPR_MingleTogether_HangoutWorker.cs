namespace Maux36.RimPsyche.Relationship
{
    public class RPR_MingleTogether_HangoutWorker : RPR_HangoutWorker
    {
        private const float MaxSpotDist = 40f;
        private const float SafeSearchRadius = 12f;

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
            IntVec3 mid = new IntVec3((a.Position.x + b.Position.x) / 2, 0, (a.Position.z + b.Position.z) / 2);

            if (!TryFindComfortableGatherSpot(a, b, mid, out IntVec3 center) && !TryFindSafeCellNear(a, b, mid, out center))
                return false;

            IntVec3 cellA = center;
            IntVec3 cellB = FindNeighbourCell(center, b, cellA);

            var lordJob = new RPR_MingleTogether_HangoutLord(a, b);
            lordJob.isRomantic = isRomantic;
            Lord lord = LordMaker.MakeNewLord(a.Faction, lordJob, a.Map, new List<Pawn> { a, b });
            if (lord == null) return false;
            lord.CurLordToil?.UpdateAllDuties();

            Job jobA = JobMaker.MakeJob(DefOfRPR.RPR_MingleTogether, center, cellA);
            Job jobB = JobMaker.MakeJob(DefOfRPR.RPR_MingleTogether, center, cellB);

            // Recipient first — this runs inside the initiator's interaction tick.
            b.jobs.StartJob(jobB, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            a.jobs.StartJob(jobA, JobCondition.InterruptForced, null, resumeCurJobAfterwards: false, cancelBusyStances: true);
            return true;
        }

        // ---------- spot finding ----------

        private static bool TryFindComfortableGatherSpot(Pawn a, Pawn b, IntVec3 mid, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            Map map = a.Map;
            var spots = map.gatherSpotLister.activeSpots;
            float bestDist = float.MaxValue;

            for (int i = 0; i < spots.Count; i++)
            {
                Thing t = spots[i].parent;
                float d = t.Position.DistanceToSquared(mid);
                if (d >= bestDist || d > MaxSpotDist * MaxSpotDist) continue;
                if (t.IsForbidden(a) || t.IsForbidden(b) || t.Fogged()) continue;
                if (!t.IsSociallyProper(a) || !t.IsSociallyProper(b)) continue;

                // Gather spots are often furniture; stand beside it.
                if (!CellFinder.TryFindRandomCellNear(t.Position, map, 2, c => c.Standable(map), out IntVec3 stand))
                    continue;
                if (!IsComfortable(stand, a) || !IsComfortable(stand, b)) continue;
                if (!a.CanReach(stand, PathEndMode.OnCell, Danger.None)) continue;
                if (!b.CanReach(stand, PathEndMode.OnCell, Danger.None)) continue;

                cell = stand;
                bestDist = d;
            }
            return cell.IsValid;
        }

        private static bool TryFindSafeCellNear(Pawn a, Pawn b, IntVec3 mid, out IntVec3 cell)
        {
            Map map = a.Map;
            int count = GenRadial.NumCellsInRadius(SafeSearchRadius);

            // RadialPattern is ordered nearest-first, so the first hit is the closest.
            for (int i = 0; i < count; i++)
            {
                IntVec3 c = mid + GenRadial.RadialPattern[i];
                if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map)) continue;
                if (c.IsForbidden(a) || c.IsForbidden(b)) continue;
                if (!IsSafe(c, a) || !IsSafe(c, b)) continue;
                if (!a.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;   // expensive checks last
                if (!b.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;

                cell = c;
                return true;
            }
            cell = IntVec3.Invalid;
            return false;
        }

        private static IntVec3 FindNeighbourCell(IntVec3 center, Pawn pawn, IntVec3 exclude)
        {
            Map map = pawn.Map;
            foreach (IntVec3 c in GenAdj.CellsAdjacent8Way(new TargetInfo(center, map)))
            {
                if (c == exclude || !c.InBounds(map) || !c.Standable(map)) continue;
                if (!IsSafe(c, pawn) || !pawn.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;
                return c;
            }
            return center;   // sharing a cell is fine as a fallback
        }

        // ---------- safety tiers ----------

        /// Pleasant: inside the comfortable range, and outdoors only if it's nice out.
        private static bool IsComfortable(IntVec3 c, Pawn p)
        {
            Map map = p.Map;
            if (c.VacuumConcernTo(p)) return false;
            if (!p.ComfortableTemperatureRange().Includes(c.GetTemperature(map))) return false;
            if (c.GetRoom(map)?.PsychologicallyOutdoors == true && !JoyUtility.EnjoyableOutsideNow(p)) return false;
            return true;
        }

        /// Merely survivable: chilly is fine, frostbite isn't.
        private static bool IsSafe(IntVec3 c, Pawn p)
        {
            Map map = p.Map;
            if (c.VacuumConcernTo(p)) return false;
            if (!p.SafeTemperatureRange().Includes(c.GetTemperature(map))) return false;
            if (map.gameConditionManager.ConditionIsActive(GameConditionDefOf.ToxicFallout) && !c.Roofed(map)) return false;
            return true;
        }

        /// Why nothing worked — judged from where they are, so the player knows what to fix.
        private static MingleFailReason Diagnose(Pawn a, Pawn b, IntVec3 mid)
        {
            float temp = mid.GetTemperature(a.Map);
            if (temp < Mathf.Max(a.SafeTemperatureRange().min, b.SafeTemperatureRange().min)) return MingleFailReason.TooCold;
            if (temp > Mathf.Min(a.SafeTemperatureRange().max, b.SafeTemperatureRange().max)) return MingleFailReason.TooHot;
            return MingleFailReason.Unsafe;
        }
    }
}