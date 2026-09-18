using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_BedLovin : RPR_MakeoutJobDriver
    {
        private const TargetIndex PartnerInd = TargetIndex.A;
        private const TargetIndex BedInd = TargetIndex.B;
        private const TargetIndex PositionInd = TargetIndex.C;
        private Pawn Partner => job.GetTarget(PartnerInd).Pawn;
        private Thing Bed => job.GetTarget(BedInd).Thing;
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
            this.FailOnDespawnedOrNull(BedInd);
            this.FailOnForbidden(BedInd);
            this.AddEndCondition(() => (LordJob == null) ? JobCondition.Incompletable : JobCondition.Ongoing);
            yield return Toils_Reserve.Reserve(BedInd, 2, 0);
            yield return MakeGatherToil(Position, false);
            yield return MakeMillAroundToil(Position);
            yield return Toils_Goto.GotoCell(Position, PathEndMode.OnCell);
            yield return GetReadyAndWait(IntVec3.Invalid);
            //Get in the bed
            Toil layDown = ToilMaker.MakeToil();
            layDown.initAction = delegate
            {
                pawn.pather.StopDead();
                pawn.jobs.curDriver.asleep = false;
                pawn.jobs.posture = PawnPosture.LayingInBed;
            };
            layDown.tickIntervalAction = delegate (int delta)
            {
                pawn.GainComfortFromCellIfPossible(delta);
            };
            yield return layDown;
            Toil lovin = ToilMaker.MakeToil("Lovin");
            lovin.defaultCompleteMode = ToilCompleteMode.Never;
            lovin.tickIntervalAction = delegate (int delta)
            {
                if (pawn.IsHashIntervalTick(100, delta))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
                pawn.GainComfortFromCellIfPossible(delta);
            };
            lovin.AddFinishAction(delegate
            {
                Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
                if ((pawn.health != null && pawn.health.hediffSet != null && pawn.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)) || (Partner.health != null && Partner.health.hediffSet != null && Partner.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)))
                {
                    thought_Memory.moodPowerFactor = 1.5f;
                }
                if (pawn.needs.mood != null)
                {
                    pawn.needs.mood.thoughts.memories.TryGainMemory(thought_Memory, Partner);
                }
                Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, pawn.Named(HistoryEventArgsNames.Doer)));
                HistoryEventDef def = (pawn.relations.DirectRelationExists(PawnRelationDefOf.Spouse, Partner) ? HistoryEventDefOf.GotLovin_Spouse : HistoryEventDefOf.GotLovin_NonSpouse);
                Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, base.pawn.Named(HistoryEventArgsNames.Doer)));
                pawn.mindState.canLovinTick = Find.TickManager.TicksGame + GenerateRandomMinTicksToNextLovin(base.pawn);
                if (ModsConfig.BiotechActive)
                {
                    Pawn pawn = ((base.pawn.gender == Gender.Male) ? base.pawn : ((Partner.gender == Gender.Male) ? Partner : null));
                    Pawn pawn2 = ((base.pawn.gender == Gender.Female) ? base.pawn : ((Partner.gender == Gender.Female) ? Partner : null));
                    if (pawn != null && pawn2 != null && Rand.Chance(JobDriver_Lovin.PregnancyChance * PregnancyUtility.PregnancyChanceForPartners(pawn2, pawn)))
                    {
                        GeneSet inheritedGeneSet = PregnancyUtility.GetInheritedGeneSet(pawn, pawn2, out bool success);
                        if (success)
                        {
                            Hediff_Pregnant hediff_Pregnant = (Hediff_Pregnant)HediffMaker.MakeHediff(HediffDefOf.PregnantHuman, pawn2);
                            hediff_Pregnant.SetParents(null, pawn, inheritedGeneSet);
                            pawn2.health.AddHediff(hediff_Pregnant);
                        }
                        else if (PawnUtility.ShouldSendNotificationAbout(pawn) || PawnUtility.ShouldSendNotificationAbout(pawn2))
                        {
                            Messages.Message("MessagePregnancyFailed".Translate(pawn.Named("FATHER"), pawn2.Named("MOTHER")) + ": " + "CombinedGenesExceedMetabolismLimits".Translate(), new LookTargets(pawn, pawn2), MessageTypeDefOf.NegativeEvent);
                        }
                    }
                }
            });
            lovin.socialMode = RandomSocialMode.Off;
            yield return lovin;
        }
    }

}

