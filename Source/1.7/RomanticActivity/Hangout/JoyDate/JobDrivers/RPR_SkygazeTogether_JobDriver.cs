using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_SkygazeTogether_JobDriver : RPR_JoyDate_JobDriver
    {
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            //No target C for Skygaze. Override RPR_JoyDate_JobDriver reservation
            return pawn.ReserveSittableOrSpot(LocationCell, job, errorOnFailed);
        }
        //Vanilla skygaze fail conditions
        protected override void SetupConditions()
        {
            this.FailOn(() => LocationCell.Roofed(pawn.Map));
            this.FailOn(() => pawn.Map.weatherManager.curWeather.preventSkygaze);
            this.FailOn(() => !JoyUtility.EnjoyableOutsideNow(pawn));
        }
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return MakeGatherToil(LocationCell);
            yield return MakeMillAroundToil(LocationCell);
            yield return Toils_Goto.GotoCell(LocationCell, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(IntVec3.Invalid);
            yield return MakeInitChatIntervalToil();
            Toil toil = ToilMaker.MakeToil("RPR_SkygazeTogether");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.socialMode = RandomSocialMode.Off;
            toil.initAction = delegate
            {
                pawn.jobs.posture = PawnPosture.LayingOnGroundFaceUp;
            };
            toil.tickIntervalAction = delegate (int delta)
            {
                JoyAndChatTick(delta, pawn.Map.gameConditionManager.AggregateSkyGazeJoyGainFactor(pawn.Map));
            };
            yield return toil;
        }
        //Vanilla JobDriver_Skygaze.GetReport
        public override string GetReport()
        {
            if (Map.TileInfo.Layer.Def.isSpace) return "Stargazing".Translate();
            if (Map.gameConditionManager.ConditionIsActive(GameConditionDefOf.Eclipse)) return "WatchingEclipse".Translate();
            if (Map.gameConditionManager.ConditionIsActive(GameConditionDefOf.Aurora)) return "WatchingAurora".Translate();
            float glow = GenCelestial.CurCelestialSunGlow(Map);
            if (glow < 0.1f) return "Stargazing".Translate();
            if (glow < 0.65f)
            {
                if (GenLocalDate.DayPercent(pawn) < 0.5f) return "WatchingSunrise".Translate();
                return "WatchingSunset".Translate();
            }
            return "CloudWatching".Translate();
        }
    }
}
