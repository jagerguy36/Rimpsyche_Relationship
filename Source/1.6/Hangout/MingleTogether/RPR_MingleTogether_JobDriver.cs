//using RimWorld;
//using System;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using Verse;
//using Verse.AI;

//namespace Maux36.RimPsyche.Relationship
//{
//    public class RPR_JobDriver_Date : JobDriver
//    {
//        protected const int ChitchatInterval = 320;
//        protected const float ArrivalRadius = 5f;

//        protected RPR_DineTogether_HangoutLord LordJob => pawn.GetLord()?.LordJob as RPR_DineTogether_HangoutLord;

//        /// Walk to the rendezvous and mill about until both pawns have arrived.
//        protected Toil MakeGatherToil()
//        {
//            Toil toil = ToilMaker.MakeToil("RPR_DateGather");
//            toil.defaultCompleteMode = ToilCompleteMode.Never;
//            toil.socialMode = RandomSocialMode.Normal;
//            toil.tickIntervalAction = delegate (int delta)
//            {
//                var lj = LordJob;
//                if (lj == null) { EndJobWith(JobCondition.Incompletable); return; }

//                IntVec3 anchor = TargetLocA;

//                if (pawn.Position.InHorDistOf(anchor, ArrivalRadius))
//                    lj.Notify_Arrived(pawn);

//                if (!pawn.pather.Moving && pawn.IsHashIntervalTick(90, delta))
//                {
//                    IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, anchor, 4f,
//                        (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p),
//                        Danger.None);
//                    if (c.IsValid && c != pawn.Position)
//                        pawn.pather.StartPath(c, PathEndMode.OnCell);
//                }
//            };
//            toil.AddEndCondition(() =>
//                (LordJob?.CheckDateStart() ?? false) ? JobCondition.Succeeded : JobCondition.Ongoing);
//            return toil;
//        }

//        /// Shared social behaviour. Never self-completes — the lord decides when it's over.
//        protected Toil MakeSocializeToil(bool faceSpot)
//        {
//            Toil toil = ToilMaker.MakeToil("RPR_DateSocialize");
//            toil.defaultCompleteMode = ToilCompleteMode.Never;
//            toil.handlingFacing = true;
//            toil.socialMode = RandomSocialMode.SuperActive;
//            toil.tickIntervalAction = delegate (int delta)
//            {
//                Pawn partner = LordJob?.Other(pawn);
//                if (partner == null || partner.Dead || !partner.Spawned)
//                {
//                    EndJobWith(JobCondition.Incompletable);
//                    return;
//                }

//                if (faceSpot) pawn.rotationTracker.FaceCell(SpotCell);
//                else pawn.rotationTracker.FaceTarget(partner);

//                pawn.GainComfortFromCellIfPossible(delta);
//                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);

//                if (pawn.IsHashIntervalTick(ChitchatInterval, delta))
//                    pawn.interactions.TryInteractWith(partner, InteractionDefOf.Chitchat);
//            };
//            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
//            return toil;
//        }
//    }

//}

//using System;
//using System.Collections.Generic;
//using Verse.AI;

//public class RPR_JobDriver_DateWander : RPR_JobDriver_Date
//{
//    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

//    protected override IEnumerable<Toil> MakeNewToils()
//    {
//        this.FailOn(() => LordJob == null);
//        if (job.GetTarget(SpotInd).HasThing) this.EndOnDespawnedOrNull(SpotInd);

//        yield return MakeGatherToil();

//        Toil stroll = MakeSocializeToil(faceSpot: false);
//        Action<int> baseTick = stroll.tickIntervalAction;
//        stroll.tickIntervalAction = delegate (int delta)
//        {
//            baseTick(delta);

//            Pawn partner = LordJob?.Other(pawn);
//            if (partner == null) return;

//            // Drift around the partner rather than a fixed point.
//            if (!pawn.pather.Moving && pawn.IsHashIntervalTick(150, delta))
//            {
//                IntVec3 c = RCellFinder.RandomWanderDestFor(pawn, partner.Position, 5f,
//                    (p, dest, root) => dest.Standable(p.Map) && !dest.IsForbidden(p),
//                    Danger.None);
//                if (c.IsValid && c != pawn.Position)
//                    pawn.pather.StartPath(c, PathEndMode.OnCell);
//            }
//        };
//        yield return stroll;
//    }
//}