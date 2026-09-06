using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutJobDriver : RPR_Interaction_JobDriver
    {
        protected const int ChitchatInterval = 320;

        /// Shared social behaviour. Never self-completes — the lord decides when it's over.
        protected Toil MakeSocializeToil(IntVec3 faceSpot)
        {
            Toil toil = ToilMaker.MakeToil("RPR_DateSocialize");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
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

                if (faceSpot.IsValid) pawn.rotationTracker.FaceCell(faceSpot);
                else pawn.rotationTracker.FaceTarget(partner);

                pawn.GainComfortFromCellIfPossible(delta);
                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None);

                if (pawn.IsHashIntervalTick(ChitchatInterval, delta))
                    pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
            };
            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
    }
}
