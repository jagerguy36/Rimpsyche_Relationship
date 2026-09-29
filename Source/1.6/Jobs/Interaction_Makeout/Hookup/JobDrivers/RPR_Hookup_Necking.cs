using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_Necking : RPR_MakeoutJobDriver
    {
        private const TargetIndex PartnerInd = TargetIndex.A;
        private const TargetIndex PositionInd = TargetIndex.B;
        private Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        private IntVec3 Position => job.GetTarget(PositionInd).Cell;

        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            Log.Message($"Making Resrevation for Necking for {pawn.LabelShort}. JobDef : {job.def.defName}");
            return pawn.Reserve(Partner, job, errorOnFailed: errorOnFailed);
            //return true;
        }

        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedOrNull(PartnerInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return MakeGatherToil(Position, false);
            yield return MakeMillAroundToil(Position);
            yield return Toils_Goto.GotoCell(Position, PathEndMode.OnCell);
            yield return GetReadyAndWait(IntVec3.Invalid);
            Toil lovin = ToilMaker.MakeToil("Lovin");
            lovin.initAction = delegate
            {
                //Nude Condition
                //if (pawn.GetLord()?.LordJob is RPR_MakeoutLord makeoutLord)
                //    makeoutLord.drawNude = true;
            };
            lovin.defaultCompleteMode = ToilCompleteMode.Never;
            lovin.tickAction = delegate
            {
                if (pawn.IsHashIntervalTick(100))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
            };
            lovin.AddFinishAction(delegate
            {
                Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
                if ((pawn.health != null && pawn.health.hediffSet != null && pawn.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)) || (Partner.health != null && Partner.health.hediffSet != null && Partner.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)))
                {
                    thought_Memory.moodPowerFactor = 0.75f;
                }
                else
                {
                    thought_Memory.moodPowerFactor = 0.5f;
                }    
                pawn.needs.mood?.thoughts.memories.TryGainMemory(thought_Memory, Partner);
                pawn.mindState.canLovinTick = Find.TickManager.TicksGame + RPR_LovinUtility.GenerateRandomMinTicksToNextLovin(base.pawn);
                Log.Message($"{pawn.LabelShort} can lovin tick became: {pawn.mindState.canLovinTick} (+ {pawn.mindState.canLovinTick - Find.TickManager.TicksGame})");
                //TODO: Tale
                //Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                //HistoryEventDef def = (pawn.relations.DirectRelationExists(PawnRelationDefOf.Spouse, Partner) ? HistoryEventDefOf.GotLovin_Spouse : HistoryEventDefOf.GotLovin_NonSpouse);
                //Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, base.pawn.Named(HistoryEventArgsNames.Doer)));
            });
            lovin.socialMode = RandomSocialMode.Off;
            yield return lovin;
        }
    }

}

