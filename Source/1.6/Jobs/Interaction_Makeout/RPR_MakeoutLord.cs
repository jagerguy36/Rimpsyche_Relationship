using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_MakeoutLord : RPR_InteractionLord
    {
        protected virtual RPR_MakeoutDef MakeoutDef => null;
        public TaleDef TaleDef => MakeoutDef?.taleDef;
        protected RPR_MakeoutLord() : base() { }
        protected RPR_MakeoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient)
        {
            durationTicks = GetRandomLovindurationTick(Initiator, Recipient);
        }
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (TaleDef != null)
            {
                TaleRecorder.RecordTale(TaleDef, Initiator, Recipient);
            }
            if (MakeoutDef != null)
            {
                Log.Message($"Logging makeout with override: {logNameOverride}");
                LogEntry_RPR_MakeoutLog entry = new LogEntry_RPR_MakeoutLog(MakeoutDef, Initiator, Recipient, logNameOverride, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
        public static int GetRandomLovindurationTick(Pawn initiator, Pawn recipient)
        {
            return 2500;
        }
        public override void ApplyOutcome(LordToil toil, bool record)
        {
            base.ApplyOutcome(toil, record);
            ApplyRelationshipOutcome(Initiator, Recipient);
        }
        public static void ApplyRelationshipOutcome(Pawn Initiator, Pawn Recipient)
        {
            var initPsyche = Initiator.compPsyche();
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(Recipient, out var relationDef) && relationDef != DefOfRPR.RPR_Sweetheart)
                return;

            if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                Log.Message("Become Lovebuddy or Dates");
                Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                Initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, Recipient);
                Initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, Recipient);
            }
            else if (Rand.Value < 1f)// RelationUtility.GetHookupSuccessChance(Initiator, Recipient)
            {
                Log.Message("Become Lovebuddy or Dates");
                Messages.Message("Became Lovebuddies", MessageTypeDefOf.NeutralEvent);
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
                        else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddDisappointedThought(directRelations[i].otherPawn, Initiator);
                        }
                    }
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
                        else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            TryAddDisappointedThought(directRelations[i].otherPawn, Recipient);
                        }
                    }
                }
                //Send Notification about cheating
                Initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, Recipient);
                Initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovebuddy, Recipient);
            }
        }
    }
}
