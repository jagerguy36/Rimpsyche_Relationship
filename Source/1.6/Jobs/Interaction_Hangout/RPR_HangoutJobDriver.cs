using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutJobDriver : RPR_Interaction_JobDriver
    {
        protected const int BaseChatIntervalTicks = 400;
        protected float chatIntervalTicks = 400f;

        /// Shared social behaviour. Never self-completes — the lord decides when it's over.
        protected Toil MakeSocializeToil(IntVec3 faceSpot)
        {
            Toil toil = ToilMaker.MakeToil("RPR_DateSocialize");
            toil.defaultCompleteMode = ToilCompleteMode.Never;
            toil.handlingFacing = true;
            toil.socialMode = RandomSocialMode.Off;
            toil.initAction = () =>
            {
                var compPsyche = pawn.compPsyche();
                if (compPsyche?.Enabled == true)
                    chatIntervalTicks = BaseChatIntervalTicks * pawn.compPsyche().Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
                Log.Message($"{pawn.LabelShort} chatIntervalTicks: {chatIntervalTicks}");
            };
            toil.tickIntervalAction = delegate (int delta)
            {
                Pawn partner = LordJob?.Other(pawn);
                if (partner == null || partner.Dead || !partner.Spawned)
                {
                    Log.Message("end condition reached");
                    EndJobWith(JobCondition.Incompletable);
                    return;
                }
                if (faceSpot.IsValid) pawn.rotationTracker.FaceCell(faceSpot);
                else pawn.rotationTracker.FaceTarget(partner);
                pawn.GainComfortFromCellIfPossible(delta);
                if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                {
                    Log.Message($"{pawn.LabelShort} called MTB with chatIntervalTicks: {chatIntervalTicks}");
                    pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);
                }
            };
            toil.AddFinishAction(() => JoyUtility.TryGainRecRoomThought(pawn));
            return toil;
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref chatIntervalTicks, "chatIntervalTicks", 320f);
        }
    }
}
