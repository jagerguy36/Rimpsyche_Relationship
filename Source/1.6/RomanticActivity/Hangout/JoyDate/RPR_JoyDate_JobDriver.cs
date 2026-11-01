using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_JoyDate_JobDriver : RPR_HangoutDriver
    {
        protected Building JoyBuilding => TargetThingC as Building;
        protected IntVec3 BuildingCell => JoyBuilding != null ? JoyBuilding.OccupiedRect().ClosestCellTo(pawn.Position) : IntVec3.Invalid;

        protected override RPR_HangoutDef HangoutDef => DefOfRPR.RPR_JoyDateHangout;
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
        protected bool JoyAndChatTick(int delta, float extraJoyGainFactor = 1f)
        {
            DateJoyTick(delta, extraJoyGainFactor);
            if (Rand.MTBEventOccurs(chatIntervalTicks, 1, delta))
                pawn.interactions.TryInteractWith(Partner, DefOfRimpsyche.Rimpsyche_StartConversation);

            return true;
        }
        private const float SocialFallbackFactor = 0.75f;
        protected void DateJoyTick(int delta, float extraJoyGainFactor = 1f)
        {
            JoyKindDef kind = job.def.joyKind;
            if (kind == null) return;

            Need_Joy joy = pawn.needs?.joy;
            if (joy == null) return;
            float factor;
            if (!joy.tolerances.BoredOf(kind))
            {
                factor = (JoyBuilding != null ? JoyBuilding.GetStatValue(StatDefOf.JoyGainFactor) : 1f) * extraJoyGainFactor;
            }
            else
            {
                if (joy.tolerances.BoredOf(JoyKindDefOf.Social)) return;
                kind = JoyKindDefOf.Social;
                factor = SocialFallbackFactor;
            }
            joy.GainJoy(factor * job.def.joyGainRate * 0.36f / 2500f * delta, kind);
            if (job.def.joySkill != null)
                pawn.skills?.GetSkill(job.def.joySkill)?.Learn(job.def.joyXpPerTick * delta);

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
