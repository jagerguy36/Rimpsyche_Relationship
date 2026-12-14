using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HookupDriver : RPR_BaseRelationJobDriver
    {
        protected virtual RPR_HookupDef HookupDef => DefOfRPR.RPR_LovinHookup;
        public TaleDef TaleDef => HookupDef?.taleDef;
        public bool drawNude = false;
        public RPR_HookupDriver PartnerHookupDriver => Partner?.jobs?.curDriver is RPR_HookupDriver driver && driver.Partner == pawn ? driver : null;
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            return true;
        }
        protected override void SetupDurationTicks()
        {
            durationTicks = (int)(1500f * Rand.Range(0.5f, 1.5f));
        }
        //Each driver calls its own outcome
        public virtual void AddLovinToilOutcome(Toil lovin, TargetIndex PartnerInd)
        {
            lovin.AddFinishAction(delegate
            {
                GiveMemory(pawn, Partner);
                pawn.compPsyche()?.Relationship.Notify_LovinWith(Partner); //Each driver records its own side.
                RecordHistory(pawn, Partner);
                ApplyTickCooldown(pawn, Partner);
                PregnancyCheck(pawn, Partner);
                //Each pawn's driver handles its own side. Partners on another map only find out by chance.
                RPR_Utility.ApplyCheating(pawn, Partner);
            });
        }
        public virtual void GiveMemory(Pawn pawn, Pawn partner) { }
        public virtual void RecordHistory(Pawn pawn, Pawn partner) { }
        public virtual void ApplyTickCooldown(Pawn pawn, Pawn partner)
        {
            pawn.mindState.canLovinTick = Find.TickManager.TicksGame + RPR_LovinUtility.GenerateRandomMinTicksToNextLovin(base.pawn);
        }
        public virtual bool PsychicBonidng(Pawn pawn, Pawn partner) { return false; }
        public virtual void PregnancyCheck(Pawn pawn, Pawn partner) { }
        protected void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (skipLog) return;
            //if (TaleDef != null)
            //{
            //    TaleRecorder.RecordTale(TaleDef, pawn, Partner);
            //}
            if (HookupDef != null)
            {
                RPR_HookupLog entry = new RPR_HookupLog(HookupDef, pawn, Partner, activityName, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        protected override void ApplyOutcome() //Runs before the lovin toil's cleanup.
        {
            var partnerDriver = PartnerDriver;
            if (partnerDriver == null) return; //Interrupt job;
            RecordInteraction();
            RPR_Utility.PromoteAfterHookup(pawn, Partner);
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref drawNude, "drawNude");
        }
    }
}
