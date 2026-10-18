using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_JoyDate_JobDriver : RPR_HangoutDriver
    {
        protected Building JoyBuilding => TargetThingC as Building;
        protected IntVec3 BuildingCell => JoyBuilding != null ? JoyBuilding.OccupiedRect().ClosestCellTo(pawn.Position) : IntVec3.Invalid;

        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_SeatedDateHangout;
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for JoyDate for {pawn.LabelShort}. JobDef : {job.def.defName} | max participants: {job.def.joyMaxParticipants} ");
            return pawn.Reserve(job.targetC, job, job.def.joyMaxParticipants, 0, null, errorOnFailed);
        }
        protected override void SetupConditions()
        {
            this.EndOnDespawnedOrNull(AdditionalInd);
        }

        /// Joy while not bored, plus the periodic chat roll. 
        protected bool JoyAndChatTick(int delta)
        {
            JoyKindDef kind = job.def.joyKind;
            //TODO: JoyTickCheckEnd 안끝나는 걸로 바꾸기
            if (kind == null || pawn.needs?.joy == null || !pawn.needs.joy.tolerances.BoredOf(kind))
                JoyUtility.JoyTickCheckEnd(pawn, delta, JoyTickFullJoyAction.None, 1f, JoyBuilding);

            if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                pawn.interactions.TryInteractWith(Partner, DefOfRimpsyche.Rimpsyche_StartConversation);

            return true;
        }
        public override object[] TaleParameters()
        {
            return new object[2]
            {
            pawn,
            base.TargetA.Thing.def
            };
        }
    }
}
