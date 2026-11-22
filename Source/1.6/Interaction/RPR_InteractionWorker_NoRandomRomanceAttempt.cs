using RimWorld;
using System.Collections.Generic;
using System.Text;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_NoRandomRomanceAttempt : InteractionWorker_RomanceAttempt
    {
        private const int TryRomanceCooldownTicks = 900000;
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            return 0f;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            Log.Message($"RPR_InteractionWorker_NoRandomRomanceAttempt called. SuccessChance: {SuccessChance(initiator, recipient)}");
            if (RPR_InteractionUtility.IsOrderedToRomance(initiator, recipient))
                initiator.relations.romanceEnableTick = Find.TickManager.TicksGame + TryRomanceCooldownTicks;
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            if (Rand.Value < SuccessChance(initiator, recipient))
            {
                //Our promotion instead of vanilla.
                RPR_Utility.Promote(initiator, recipient, out List<Pawn> exesA, out List<Pawn> exesB, out List<Pawn> culledA, out List<Pawn> culledB);
                TaleRecorder.RecordTale(TaleDefOf.BecameLover, initiator, recipient);
                bool createdBond = CanCreatePsychicBondBetween(initiator, recipient) && TryCreatePsychicBondBetween(initiator, recipient);
                extraSentencePacks.Add(RulePackDefOf.Sentence_RomanceAttemptAccepted);
                if (!PawnUtility.ShouldSendNotificationAbout(initiator) && !PawnUtility.ShouldSendNotificationAbout(recipient)) return;
                GetNewLoversLetter(initiator, recipient, exesA, exesB, createdBond, out letterText, out letterLabel, out letterDef, out lookTargets);
                var sb = new StringBuilder(letterText);
                for (int i = 0; i < culledA.Count; i++)
                {
                    if (culledA[i].Dead) continue;
                    sb.Append("\n\n").Append("RPR_LetterEndedCasual".Translate(initiator.Named("PAWN1"), culledA[i].Named("PAWN2")).Resolve());
                }
                for (int i = 0; i < culledB.Count; i++)
                {
                    if (culledB[i].Dead) continue;
                    sb.Append("\n\n").Append("RPR_LetterEndedCasual".Translate(recipient.Named("PAWN1"), culledB[i].Named("PAWN2")).Resolve());
                }
                letterText = sb.ToString();
                return;
            }
            //Failure: vanilla's.
            initiator.needs.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.RebuffedMyRomanceAttempt, recipient);
            recipient.needs.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.FailedRomanceAttemptOnMe, initiator);
            if (recipient.needs.mood != null && recipient.relations.OpinionOf(initiator) <= 0)
                recipient.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.FailedRomanceAttemptOnMeLowOpinionMood, initiator);
            extraSentencePacks.Add(RulePackDefOf.Sentence_RomanceAttemptRejected);
        }
    }
}
