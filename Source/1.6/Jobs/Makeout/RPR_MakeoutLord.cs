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
        public bool drawNude = false;
        public bool isExplicit = false;
        protected RPR_MakeoutLord() : base() { }
        protected RPR_MakeoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient) { }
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
        protected override void ApplyOutcome(LordToil toil)
        {
            base.ApplyOutcome(toil);
            Log.Message($"RPR_MakeoutLord Applying outcome. InitScore:{InitScore} | ReciScore: {ReciScore}");
            if (isExplicit)
            {
                Initiator.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.GotSomeLovin, Recipient);
                Recipient.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.GotSomeLovin, Initiator);
            }
            else
            {
                //Add Makeout Thought
                Initiator.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.GotSomeLovin, Recipient);
                Recipient.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.GotSomeLovin, Initiator);
            }
            var relationToAdd = DefOfRPR.RPR_Lovebuddy;
            bool isEntryPoint = true;
            var initPsyche = Initiator.compPsyche();
            if (initPsyche.Sexuality.TryGetRomanticRelationDef(Recipient, out var relationDef) && relationDef == DefOfRPR.RPR_Sweetheart)
            {
                relationToAdd = DefOfRPR.RPR_Date;
                isEntryPoint = false;
                Initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, Recipient);
            }
            if (!isEntryPoint || Rand.Value < 1f) // RelationUtility.GetHookupSuccessChance(Initiator, Recipient)
            {
                //Add lovebuddy or date relationship
                if (isEntryPoint)
                {
                    Messages.Message("Became Lovebuddies", MessageTypeDefOf.NeutralEvent);
                }
                else
                {
                    Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
                }
                Log.Message("Become Lovebuddy or Dates");
                Initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, Recipient);
                if (isEntryPoint)
                {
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
                }
                Initiator.relations.AddDirectRelation(relationToAdd, Recipient);
            }
            //Apply other outcomes;
            if (isExplicit)
            {
                ApplyLovinOutcome(Initiator, Recipient);
            }
        }
        public virtual void ApplyLovinOutcome(Pawn Initiator, Pawn Recipient)
        {
            //Find.HistoryEventsManager.RecordEvent(new HistoryEvent(HistoryEventDefOf.GotLovin, base.pawn.Named(HistoryEventArgsNames.Doer)));
            //HistoryEventDef def = (base.pawn.relations.DirectRelationExists(PawnRelationDefOf.Spouse, Partner) ? HistoryEventDefOf.GotLovin_Spouse : HistoryEventDefOf.GotLovin_NonSpouse);
            //Find.HistoryEventsManager.RecordEvent(new HistoryEvent(def, base.pawn.Named(HistoryEventArgsNames.Doer)));
            Initiator.mindState.canLovinTick = Find.TickManager.TicksGame + JobDriver_Lovin.GenerateRandomMinTicksToNextLovin(Initiator);
            Recipient.mindState.canLovinTick = Find.TickManager.TicksGame + JobDriver_Lovin.GenerateRandomMinTicksToNextLovin(Recipient);
            if (ModsConfig.BiotechActive)
            {
                Pawn pawn = ((Initiator.gender == Gender.Male) ? Initiator : ((Recipient.gender == Gender.Male) ? Recipient : null));
                Pawn pawn2 = ((Initiator.gender == Gender.Female) ? Initiator : ((Recipient.gender == Gender.Female) ? Recipient : null));
                if (pawn != null && pawn2 != null && Rand.Chance(JobDriver_Lovin.PregnancyChance * PregnancyUtility.PregnancyChanceForPartners(pawn2, pawn)))
                {
                    bool success;
                    GeneSet inheritedGeneSet = PregnancyUtility.GetInheritedGeneSet(pawn, pawn2, out success);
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
        }
    }
}
