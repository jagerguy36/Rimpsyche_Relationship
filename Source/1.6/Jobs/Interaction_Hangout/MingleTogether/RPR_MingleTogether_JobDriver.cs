using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
   public class RPR_MingleTogether_JobDriver : RPR_HangoutJobDriver
    {
        private const TargetIndex CenterInd = TargetIndex.A;   // where they're spending time
        private const TargetIndex StartInd  = TargetIndex.B;   // this pawn's own starting cell

        private const float WanderRadius = RPR_MingleTogether_HangoutWorker.WanderRadius;
        private const float StayNearPartner = 5f;   // keeps them inside interaction range
        private const int   StrollIntervalTicks = 600;

        private IntVec3 Center => job.GetTarget(CenterInd).Cell;
        private IntVec3 Start  => job.GetTarget(StartInd).Cell;

        // No venue, no seat — nothing to reserve, so this can't fail on a conflict.
        public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);

            yield return MakeGatherToil(Center, false);
            yield return MakeMillAroundToil(Center);
            yield return Toils_Goto.GotoCell(Start, PathEndMode.OnCell);
            yield return GetReadyAndWait(Start);
            yield return MakeMingleToil();
        }

        /// Like MakeSocializeToil, but they drift around together instead of sitting.
        private Toil MakeMingleToil()
        {
            Toil toil = ToilMaker.MakeToil("RPR_Mingle");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            job.locomotionUrgency = LocomotionUrgency.Amble;

            toil.initAction = () =>
            {
                var compPsyche = pawn.compPsyche();
                if (compPsyche?.Enabled == true)
                    chatIntervalTicks = BaseChatIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
            };

            toil.tickIntervalAction = delegate (int delta)
            {
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || partner.Dead || !partner.Spawned)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }

                if (!pawn.pather.Moving)
                {
                    // Only face them when standing still, so walking doesn't jitter.
                    pawn.rotationTracker.FaceTarget(partner);
                    pawn.GainComfortFromCellIfPossible(delta);
                    if (pawn.IsHashIntervalTick(StrollIntervalTicks, delta))
                        TryStrollNear(partner);
                }

                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                    pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
            };

            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }

        private void TryStrollNear(Pawn partner)
        {
            Room room = Center.GetRoom(pawn.Map);

            IntVec3 dest = RCellFinder.RandomWanderDestFor(pawn, Center, WanderRadius,
                (p, c, root) => c.Standable(p.Map)
                            && !c.IsForbidden(p)
                            && c.GetRoom(p.Map) == room                     // stay in the area we vetted
                            && c.InHorDistOf(partner.Position, StayNearPartner),
                Danger.None);

            if (dest.IsValid && dest != pawn.Position)
                pawn.pather.StartPath(dest, PathEndMode.OnCell);
        }
    }
}