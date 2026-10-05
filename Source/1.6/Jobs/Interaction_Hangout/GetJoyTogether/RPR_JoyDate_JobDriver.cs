using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_JoyDate_JobDriver : RPR_HangoutJobDriver
    {
        protected const TargetIndex BuildingInd = TargetIndex.A;

        protected Building JoyBuilding => TargetThingA as Building;
        protected IntVec3 BuildingCell => JoyBuilding != null ? JoyBuilding.OccupiedRect().ClosestCellTo(pawn.Position) : IntVec3.Invalid;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, job.def.joyMaxParticipants, 0, null, errorOnFailed);
        }

        protected void InitChatInterval()
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche?.Enabled == true)
                chatIntervalTicks = BaseChatIntervalTicks * compPsyche.Evaluate(RelationshipFormula.RPR_HangoutChatFactor);
            Log.Message($"{pawn.LabelShort} chatIntervalTicks: {chatIntervalTicks}");
        }

        /// Joy while not bored, plus the periodic chat roll. 
        protected bool JoyAndChatTick(int delta)
        {
            Pawn partner = LordJob?.Other(pawn);
            if (partner == null || partner.Dead || !partner.Spawned)
            {
                EndJobWith(JobCondition.Incompletable);
                return false;
            }

            JoyKindDef kind = job.def.joyKind;
            if (kind == null || pawn.needs?.joy == null || !pawn.needs.joy.tolerances.BoredOf(kind))
                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, 1f, JoyBuilding);

            if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                pawn.interactions.TryInteractWith(partner, DefOfRimpsyche.Rimpsyche_StartConversation);

            return true;
        }

        public override object[] TaleParameters() => [pawn, TargetA.Thing.def];
    }
}
