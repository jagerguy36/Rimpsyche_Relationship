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
        public bool shouldCheckBond = false;
        public RPR_HookupDriver PartnerHookupDriver => Partner?.jobs?.curDriver is RPR_HookupDriver driver && driver.Partner == pawn ? driver : null;
        protected override bool TryMakeActivityReservations(bool errorOnFailed)
        {
            Log.Message("RPR_HookupDriver called activity reservation");
            shouldCheckBond = InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, Partner);
            return true;
        }
        protected override void SetupDurationTicks()
        {
            durationTicks = (int)(1500f * Rand.Range(0.5f, 1.5f));
        }
        public virtual void AddLovinToilOutcome(Toil lovin, TargetIndex PartnerInd)
        {
            lovin.AddFinishAction(delegate
            {
                Log.Message("Finish action of lovin toil");
                GiveMemory(pawn, Partner);
                RecordHistory(pawn, Partner);
                ApplyTickCooldown(pawn, Partner);
                PregnancyCheck(pawn, Partner);
                //Each pawn's driver handles its own side. Partners on another map don't find out.
                RPR_Utility.ApplyCheating(pawn, Partner);
            });
        }
        public virtual void GiveMemory(Pawn pawn, Pawn partner) { }
        public virtual void RecordHistory(Pawn pawn, Pawn partner) { }
        public virtual void ApplyTickCooldown(Pawn pawn, Pawn partner)
        {
            pawn.mindState.canLovinTick = Find.TickManager.TicksGame + RPR_LovinUtility.GenerateRandomMinTicksToNextLovin(base.pawn);
            Log.Message($"{pawn.LabelShort} can lovin tick became: {pawn.mindState.canLovinTick} (+ {pawn.mindState.canLovinTick - Find.TickManager.TicksGame})");
        }
        public virtual bool PsychicBonidng(Pawn pawn, Pawn partner) { return false; }
        public virtual void PregnancyCheck(Pawn pawn, Pawn partner) { }
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            Log.Message($"RecordInteraction called.");
            if (skipLog) return;
            //if (TaleDef != null)
            //{
            //    TaleRecorder.RecordTale(TaleDef, pawn, Partner);
            //}
            if (HookupDef != null)
            {
                RPR_HookupLog entry = new RPR_HookupLog(HookupDef, pawn, Partner, activityName, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        protected override void ApplyOutcome()
        {
            Log.Message($"MakeoutLord Applying outcome.");
            var partnerDriver = PartnerDriver;
            if (partnerDriver == null) return; //Interrupt job;
            RecordInteraction();
            if (shouldCheckBond) return; //Pawns who would have created bond should not become lovebuddies.
            if (Rand.Value < RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(pawn, Partner))
                RPR_Utility.MakeLoveBuddies(pawn, Partner);
        }
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref drawNude, "drawNude");
            Scribe_Values.Look(ref shouldCheckBond, "shouldCheckBond");
        }
    }
}
