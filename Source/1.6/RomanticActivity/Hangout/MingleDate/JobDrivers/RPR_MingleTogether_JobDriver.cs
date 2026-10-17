using RimWorld;
using System.Collections.Generic;
using Unity.Jobs;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_MingleTogether_JobDriver : RPR_HangoutDriver
    {
        private IntVec3 Start => job.GetTarget(LocationInd).Cell;
        private IntVec3 Center => job.GetTarget(AdditionalInd).Cell;
        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_MingleHangout;

        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            return true;
        }

        protected void InitChatInterval()
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled == true)
                chatIntervalTicks = BaseChatIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
        }

        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return MakeGatherToil(Center, false);
            yield return MakeMillAroundToil(Center);
            yield return Toils_Goto.GotoCell(Start, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(Start);
            yield return Toils_General.DoAtomic(delegate
            {
                job.locomotionUrgency = LocomotionUrgency.Amble;
            });
            yield return MakeInitChatIntervalToil();
            yield return MakeMingleToil();
            Toil chooseCell = FindStrollPosition(LocationInd);
            yield return chooseCell;
            yield return Toils_Reserve.ReserveDestination(LocationInd);
            Toil gotoSpot = Toils_Goto.GotoCell(LocationInd, PathEndMode.OnCell);
            gotoSpot.socialMode = RandomSocialMode.Off;
            yield return gotoSpot;
            yield return MakeMingleToil();
            yield return Toils_Reserve.ReleaseDestination();
            yield return Toils_Jump.Jump(chooseCell);
        }

        private Toil MakeMingleToil()
        {
            Toil toil = ToilMaker.MakeToil("RPR_Mingle");
            toil.defaultCompleteMode = ToilCompleteMode.Delay;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.initAction = () => ticksLeftThisToil = Rand.Range(300, 600);
            toil.tickIntervalAction = delegate (int delta)
            {
                pawn.rotationTracker.FaceTarget(Partner);
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                    pawn.interactions.TryInteractWith(Partner, DefOfRimpsyche.Rimpsyche_StartConversation);
            };
            return toil;
        }

        private Toil FindStrollPosition(TargetIndex targetInd)
        {
            Toil findCell = ToilMaker.MakeToil("FindStrollPosition");
            findCell.initAction = delegate
            {
                IntVec3 dest = RPR_MingleDate_HangoutWorker.GetExactWanderDest(pawn, Center);
                if (dest.IsValid && dest != pawn.Position)
                    pawn.CurJob.SetTarget(targetInd, dest);
            };
            return findCell;
        }
    }
}