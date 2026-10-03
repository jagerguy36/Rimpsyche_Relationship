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
        private IntVec3 Center => job.GetTarget(CenterInd).Cell;
        private IntVec3 Start  => job.GetTarget(StartInd).Cell;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return true;
        }

        protected void InitChatInterval()
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled == true)
                chatIntervalTicks = BaseChatIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);

            yield return MakeGatherToil(Center, false);
            yield return MakeMillAroundToil(Center);
            yield return Toils_Goto.GotoCell(Start, PathEndMode.OnCell);
            yield return GetReadyAndWait(Start);
            yield return Toils_General.DoAtomic(delegate
            {
                InitChatInterval();
                job.locomotionUrgency = LocomotionUrgency.Amble;
            });
            yield return MakeMingleToil();
            Toil chooseCell = FindStrollPosition(TargetIndex.B);
            yield return chooseCell;
            yield return Toils_Reserve.Reserve(TargetIndex.B);
            yield return Toils_Reserve.ReserveDestination(TargetIndex.B);
            Toil gotoShotPlace = Toils_Goto.GotoCell(TargetIndex.B, PathEndMode.OnCell);
            gotoShotPlace.socialMode = RandomSocialMode.Off;
            yield return gotoShotPlace;
            yield return MakeMingleToil();
            yield return Toils_Reserve.Release(TargetIndex.B);
            yield return Toils_Jump.Jump(chooseCell);
        }

        private Toil MakeMingleToil()
        {
            Toil toil = ToilMaker.MakeToil("RPR_Mingle");
            toil.defaultCompleteMode = ToilCompleteMode.Delay;
            toil.defaultDuration = Rand.Range(300, 600);
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.tickIntervalAction = delegate (int delta)
            {
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || partner.Dead || !partner.Spawned)
                {
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                pawn.rotationTracker.FaceTarget(partner);
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                    pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
            };
            return toil;
        }

        private Toil FindStrollPosition(TargetIndex targetInd)
        {
            Toil findCell = ToilMaker.MakeToil("FindStrollPosition");
            findCell.initAction = delegate
            {
                IntVec3 dest = RPR_MingleTogether_HangoutWorker.GetExactWanderDest(pawn, Center);
                if (dest.IsValid && dest != pawn.Position)
                    pawn.CurJob.SetTarget(targetInd, dest);
            };
            return findCell;
        }
    }
}