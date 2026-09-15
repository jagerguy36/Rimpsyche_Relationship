using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_HangoutLord : RPR_InteractionLord
    {
        protected virtual RPR_HangoutDef HangoutDef => null;
        public TaleDef TaleDef => HangoutDef?.taleDef;
        protected RPR_HangoutLord() : base() { }
        protected RPR_HangoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient) { }
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (TaleDef != null)
            {
                TaleRecorder.RecordTale(TaleDef, Initiator, Recipient);
            }
            if (HangoutDef != null)
            {
                Log.Message($"Logging hangout with override: {logNameOverride}");
                LogEntry_RPR_HangoutLog entry = new LogEntry_RPR_HangoutLog(HangoutDef, Initiator, Recipient, logNameOverride, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        protected override void ApplyOutcome(LordToil toil)
        {
            base.ApplyOutcome(toil);
            Log.Message("Applying outcome for hangout");
            // Add hangout thoughts to both

            if (isRomantic && Rand.Value < 1)
            {
                Log.Message("Become Sweethearts or Dates");
                List<DirectPawnRelation> directRelations;
                //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
                if (new HistoryEvent(Initiator.GetHistoryEventForLoveRelationCountPlusOne(), Initiator.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                {
                    directRelations = Initiator.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddCheaterThought(directRelations[i].otherPawn, Initiator);
                        }
                    }
                    //For all date relations, Try Add reduced Cheater thought
                }
                if (new HistoryEvent(Recipient.GetHistoryEventForLoveRelationCountPlusOne(), Recipient.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo())
                {
                    directRelations = Recipient.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddCheaterThought(directRelations[i].otherPawn, Recipient);
                        }
                    }
                    //For all date relations, Try Add reduced Cheater thought
                }
                //Add sweetheart relationship
                Initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, Recipient);
                Initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_ExLovefriend, Recipient);
                Initiator.relations.AddDirectRelation(DefOfRPR.RPR_Sweetheart, Recipient);
                //TaleRecorder.RecordTale(TaleDefOf.BecameLover, Initiator, Recipient);
                //Send Letter
            }
        }
        private void TryAddCheaterThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs.mood != null)
            {
                //TODO: Make a new cheated on thought or adjust it before gaining
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
        }
    }
}
