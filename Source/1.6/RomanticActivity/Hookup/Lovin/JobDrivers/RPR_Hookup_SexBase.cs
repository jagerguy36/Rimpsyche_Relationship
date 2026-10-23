using RimWorld;
using System.Linq;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_Hookup_SexBase : RPR_HookupDriver
    {
        public override void GiveMemory(Pawn pawn, Pawn partner)
        {
            Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
            if ((pawn.health != null && pawn.health.hediffSet != null && pawn.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)) || (partner.health != null && partner.health.hediffSet != null && partner.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)))
            {
                thought_Memory.moodPowerFactor = 1.5f;
            }
            pawn.needs.mood?.thoughts.memories.TryGainMemory(thought_Memory, partner);
            //Each pawn's driver adds its own side of the relationship.
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled == true && partner.compPsyche()?.Enabled == true)
                pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
        }
        public override void RecordHistory(Pawn pawn, Pawn partner)
        {
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, pawn.Named(HistoryEventArgsNames.Doer)));
            HistoryEventDef def = (pawn.relations.DirectRelationExists(PawnRelationDefOf.Spouse, partner) ? HistoryEventDefOf.GotLovin_Spouse : HistoryEventDefOf.GotLovin_NonSpouse);
            Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, pawn.Named(HistoryEventArgsNames.Doer)));
        }
        public override bool PsychicBonidng(Pawn pawn, Pawn partner)
        {
            bool bondCreated = InteractionWorker_RomanceAttempt.CanCreatePsychicBondBetween(pawn, partner) && InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween(pawn, partner);
            if (bondCreated && (PawnUtility.ShouldSendNotificationAbout(pawn) || PawnUtility.ShouldSendNotificationAbout(partner)))
            {
                Find.LetterStack.ReceiveLetter("LetterPsychicBondCreatedLovinLabel".Translate(), "LetterPsychicBondCreatedLovinText".Translate(pawn.Named("BONDPAWN"), partner.Named("OTHERPAWN")), LetterDefOf.PositiveEvent, new LookTargets(pawn, partner));
            }
            return bondCreated;
        }
        public override void PregnancyCheck(Pawn pawn, Pawn partner)
        {
            if (ModsConfig.BiotechActive)
            {
                Pawn pawn1 = ((pawn.gender == Gender.Male) ? pawn : ((partner.gender == Gender.Male) ? partner : null));
                Pawn pawn2 = ((pawn.gender == Gender.Female) ? pawn : ((partner.gender == Gender.Female) ? partner : null));
                if (pawn1 != null && pawn2 != null && Rand.Chance(JobDriver_Lovin.PregnancyChance * PregnancyUtility.PregnancyChanceForPartners(pawn2, pawn1)))
                {
                    GeneSet inheritedGeneSet = PregnancyUtility.GetInheritedGeneSet(pawn1, pawn2, out bool success);
                    if (success)
                    {
                        Hediff_Pregnant hediff_Pregnant = (Hediff_Pregnant)HediffMaker.MakeHediff(HediffDefOf.PregnantHuman, pawn2);
                        hediff_Pregnant.SetParents(null, pawn1, inheritedGeneSet);
                        pawn2.health.AddHediff(hediff_Pregnant);
                    }
                    else if (PawnUtility.ShouldSendNotificationAbout(pawn1) || PawnUtility.ShouldSendNotificationAbout(pawn2))
                    {
                        Messages.Message("MessagePregnancyFailed".Translate(pawn1.Named("FATHER"), pawn2.Named("MOTHER")) + ": " + "CombinedGenesExceedMetabolismLimits".Translate(), new LookTargets(pawn1, pawn2), MessageTypeDefOf.NegativeEvent);
                    }
                }
            }
        }
    }
}
