using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_MakeoutJobDriver : RPR_Interaction_JobDriver
    {
        public virtual void AddLovinOutcome(Toil lovin, TargetIndex PartnerInd)
        {
            lovin.AddFinishAction(delegate
            {
                var pawn = lovin.actor;
                var partner = pawn.CurJob.GetTarget(PartnerInd).Pawn;
                GiveMemory(pawn, partner);
                Record(pawn, partner);
                ApplyTickCooldown(pawn, partner);
                PregnancyCheck(pawn, partner);
            });
        }
        public virtual void GiveMemory(Pawn pawn, Pawn partner) { }
        public virtual void Record(Pawn pawn, Pawn partner) { }
        public virtual void ApplyTickCooldown(Pawn pawn, Pawn partner)
        {
            pawn.mindState.canLovinTick = Find.TickManager.TicksGame + RPR_LovinUtility.GenerateRandomMinTicksToNextLovin(base.pawn);
            Log.Message($"{pawn.LabelShort} can lovin tick became: {pawn.mindState.canLovinTick} (+ {pawn.mindState.canLovinTick - Find.TickManager.TicksGame})");
        }
        public virtual bool PsychicBonidng(Pawn pawn, Pawn partner) {  return false; }
        public virtual void PregnancyCheck(Pawn pawn, Pawn partner) { }
    }
}
