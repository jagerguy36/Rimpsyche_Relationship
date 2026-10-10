using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_Utility
    {
        private static InteractionWorker_RomanceAttempt RomanceWorkerInt;
        public static InteractionWorker_RomanceAttempt RomanceWorker
        {
            get
            {
                RomanceWorkerInt ??= new InteractionWorker_RomanceAttempt();
                return RomanceWorkerInt;
            }
        }

        public static bool HasMemoryOf(Pawn pawn, Pawn other, ThoughtDef def)
        {
            List<Thought_Memory> memories = pawn.needs?.mood?.thoughts?.memories?.Memories;
            if (memories == null) return false;

            for (int i = 0; i < memories.Count; i++)
            {
                if (memories[i].def == def && memories[i].otherPawn == other)
                    return true;
            }
            return false;
        }
        public static void RemoveMemoryBothWays(Pawn a, Pawn b, ThoughtDef def)
        {
            a.needs?.mood?.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(def, b);
            b.needs?.mood?.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(def, a);
        }
        public static void GiveMemorySocial(Pawn rejected, Pawn rejecter, ThoughtDef def, float factor = 1f)
        {
            var letDownThought = (Thought_MemorySocial)Activator.CreateInstance(def.ThoughtClass);
            letDownThought.def = def;
            letDownThought.Init();
            if (factor != 1f)
            {
                letDownThought.opinionOffset *= factor;
                letDownThought.durationTicksOverride = (int)(letDownThought.def.durationDays * 60000f * factor);
                letDownThought.moodOffset = (int)(letDownThought.moodOffset * factor);
            }
            Log.Message($"GiveMemorySocial called with {factor}. {letDownThought.opinionOffset} -> {letDownThought.opinionOffset * factor}");
            rejected.needs?.mood?.thoughts?.memories?.TryGainMemory(letDownThought, rejecter);
        }
        public static bool AnyRomanticRelationExists(Pawn first, Pawn second, bool includeLovebuddy = true)
        {
            var firstPsyche = first.compPsyche();
            return AnyRomanticRelationExists(firstPsyche, second, includeLovebuddy);
        }
        public static bool AnyRomanticRelationExists(CompPsyche firstPsyche, Pawn second, bool includeLovebuddy = true)
        {
            if (firstPsyche?.TryGetRomanticRelationDef(second, out var relation) == true)
            {
                if (!includeLovebuddy)
                {
                    return relation != DefOfRPR.RPR_Lovebuddy;
                }
                return true;
            }
            return false;
        }
        public static bool PsychicBondExistsBetween(Pawn pawn1, Pawn pawn2)
        {
            if (!ModsConfig.BiotechActive)
                return false;
            if (pawn1.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.PsychicBond) is not Hediff_PsychicBond hediff_PsychicBond1 ||
                pawn2.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.PsychicBond) is not Hediff_PsychicBond hediff_PsychicBond2)
                return false;
            if (hediff_PsychicBond1.target is not Pawn pawn1Target || hediff_PsychicBond2.target is not Pawn pawn2Target)
                return false;
            return (pawn1Target == pawn2 && pawn2Target == pawn1);
        }
        public static void MakeSweetHearts(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Became Sweethearts", MessageTypeDefOf.NeutralEvent);
            List<DirectPawnRelation> directRelations;
            //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
            if (!HasAvailablePartnerSlot(initiator))
            {
                directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, initiator, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                    }
                }
            }
            if (!HasAvailablePartnerSlot(recipient))
            {
                directRelations = recipient.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, recipient, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                    }
                }
            }
            //Send Notification about cheating
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
        }
        public static void MakeLoveBuddies(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Became Lovebuddies", MessageTypeDefOf.NeutralEvent);
            List<DirectPawnRelation> directRelations;
            //Check if there is no available spots. If so, all committed relationship gets cheated on *0.5 thoughts. Date gets *0.25 thoughts
            if (!HasAvailablePartnerSlot(initiator))
            {
                directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, initiator, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                    }
                }
            }
            if (!HasAvailablePartnerSlot(recipient))
            {
                directRelations = recipient.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddCheaterThought(directRelations[i].otherPawn, recipient, 0.5f);
                    }
                    else if ((directRelations[i].def == DefOfRPR.RPR_Date) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                    }
                }
            }
            //Send Notification about cheating
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
        }
        public static void MakeDates(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Started Dating", MessageTypeDefOf.NeutralEvent);
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            ExpireCrush(initiator, recipient);
            ExpireCrush(recipient, initiator);
        }
        public static void MakeLoveFriends(Pawn initiator, Pawn recipient)
        {
            Messages.Message("Became Lovefriends", MessageTypeDefOf.NeutralEvent);
            RomanceWorker.BreakLoverAndFianceRelations(initiator, out var oldLoversAndFiances);
            RomanceWorker.BreakLoverAndFianceRelations(recipient, out var oldLoversAndFiances2);
            RemoveBrokeUpAndFailedRomanceThoughts(initiator, recipient);
            RemoveBrokeUpAndFailedRomanceThoughts(recipient, initiator);
            for (int i = 0; i < oldLoversAndFiances.Count; i++)
            {
                TryAddCheaterThought(oldLoversAndFiances[i], initiator);
            }
            for (int j = 0; j < oldLoversAndFiances2.Count; j++)
            {
                TryAddCheaterThought(oldLoversAndFiances2[j], recipient);
            }
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Date, recipient);
            initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, recipient);
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);

            //cull other non-committed relationships at make official point
            List<DirectPawnRelation> directRelations;
            if (!HasAvailablePartnerSlot(initiator))
            {
                directRelations = initiator.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        if (directRelations[i].def == DefOfRPR.RPR_Date)
                            TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                        initiator.relations.TryRemoveDirectRelation(directRelations[i].def, directRelations[i].otherPawn);
                    }
                }
            }
            if (!HasAvailablePartnerSlot(recipient))
            {
                directRelations = recipient.relations.DirectRelations;
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                    {
                        if (directRelations[i].def == DefOfRPR.RPR_Date)
                            TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                        recipient.relations.TryRemoveDirectRelation(directRelations[i].def, directRelations[i].otherPawn);
                    }
                }
            }
            //TODO: LogLetter esp. extraSentencePacks
            if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                List<RulePackDef> extraSentencePacks = new();
                RomanceWorker.GetNewLoversLetter(initiator, recipient, oldLoversAndFiances, oldLoversAndFiances2, false, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets);
                //TODO: needs custom Accepted extra sentence that does not include "wants to share bed" part
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_MakeOfficialAccepted);

                PlayLogEntry_Interaction playLogEntry_Interaction = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_MakeOfficial, initiator, recipient, extraSentencePacks);
                Find.PlayLog.Add(playLogEntry_Interaction);
                string text = playLogEntry_Interaction.ToGameStringFromPOV(initiator);
                letterText += "RPR_NeedDoubleBed".Translate();
                if (!letterText.NullOrEmpty())
                {
                    text = text + "\n\n" + letterText;
                }
                Find.LetterStack.ReceiveLetter(letterLabel, text, letterDef, lookTargets ?? ((LookTargets)initiator));
            }
        }
        public enum PromotionStep: byte
        {
            OnlyBond = 0,
            MoveIn = 1,
            NewLovers = 2
        }
        public static void BondAndBecomeLovers(Pawn initiator, Pawn recipient, bool fromHangout)
        {
            // Promote to Lovers
            List<Pawn> oldLoversAndFiances = [];
            List<Pawn> oldLoversAndFiances2 = [];
            var existingLoveRelationshipdDef = LovePartnerRelationUtility.ExistingLoveRealtionshipBetween(initiator, recipient)?.def;
            PromotionStep relationshipProgress = PromotionStep.OnlyBond;
            if (existingLoveRelationshipdDef == null) //New committed relationship is created
            {
                relationshipProgress = PromotionStep.NewLovers;
                RomanceWorker.BreakLoverAndFianceRelations(initiator, out oldLoversAndFiances);
                RomanceWorker.BreakLoverAndFianceRelations(recipient, out oldLoversAndFiances2);
                RemoveBrokeUpAndFailedRomanceThoughts(initiator, recipient);
                RemoveBrokeUpAndFailedRomanceThoughts(recipient, initiator);
                for (int i = 0; i < oldLoversAndFiances.Count; i++)
                {
                    TryAddCheaterThought(oldLoversAndFiances[i], initiator);
                }
                for (int j = 0; j < oldLoversAndFiances2.Count; j++)
                {
                    TryAddCheaterThought(oldLoversAndFiances2[j], recipient);
                }
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Date, recipient);
                initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, recipient);
                initiator.relations.AddDirectRelation(PawnRelationDefOf.Lover, recipient);
                //cull other non-committed relationships at make official point
                List<DirectPawnRelation> directRelations;
                if (!HasAvailablePartnerSlot(initiator))
                {
                    directRelations = initiator.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            if (directRelations[i].def == DefOfRPR.RPR_Date)
                                TryAddDisappointedThought(directRelations[i].otherPawn, initiator);
                            initiator.relations.TryRemoveDirectRelation(directRelations[i].def, directRelations[i].otherPawn);
                        }
                    }
                }
                if (!HasAvailablePartnerSlot(recipient))
                {
                    directRelations = recipient.relations.DirectRelations;
                    for (int i = 0; i < directRelations.Count; i++)
                    {
                        if (RelationshipDatabase.NonCommittedRelationsHash.Contains(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed))
                        {
                            if (directRelations[i].def == DefOfRPR.RPR_Date)
                                TryAddDisappointedThought(directRelations[i].otherPawn, recipient);
                            recipient.relations.TryRemoveDirectRelation(directRelations[i].def, directRelations[i].otherPawn);
                        }
                    }
                }
            }
            else if (existingLoveRelationshipdDef == DefOfRPR.RPR_Lovefriend)
            {
                relationshipProgress = PromotionStep.MoveIn;
                RemoveMemoryBothWays(initiator, recipient, DefOfRPR.RPR_MoveInDeclined);
                initiator.relations.TryRemoveDirectRelation(existingLoveRelationshipdDef, recipient);
                initiator.relations.AddDirectRelation(PawnRelationDefOf.Lover, recipient);
            }
            Log.Message($"relationshipProgress: {relationshipProgress}");

            // Create Bond
            InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween(initiator, recipient);
            Log.Message("Bed share logging");
            Log.Message($"BedUtility.WillingToShareBed(initiator, recipient): {BedUtility.WillingToShareBed(initiator, recipient)}");
            Log.Message($"BedUtility.WillingToShareBed(recipient, initiator): {BedUtility.WillingToShareBed(recipient, initiator)}");
            Building_Bed ownedBed = initiator.ownership.OwnedBed;
            Log.Message($"ownedBed.AnyUnownedSleepingSlot: {ownedBed.AnyUnownedSleepingSlot}");
            LovePartnerRelationUtility.TryToShareBed(initiator, recipient);

            // Notify
            // Hookups notify Becoming Bonded when they form the bond, so no need to notify it again here.
            // Hangouts interactions should log as asking, Hookup interactions log as becoming lovers from the bond.
            if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                //Only bonded
                if (relationshipProgress == PromotionStep.OnlyBond)
                {
                    if (fromHangout)
                        Find.LetterStack.ReceiveLetter("LetterPsychicBondCreatedLovinLabel".Translate(), "LetterPsychicBondCreatedLovinText".Translate(initiator.Named("BONDPAWN"), recipient.Named("OTHERPAWN")), LetterDefOf.PositiveEvent, new LookTargets(initiator, recipient));
                    return;
                }
                List<RulePackDef> extraSentencePacks = new();
                PlayLogEntry_Interaction playLogEntry_Interaction;
                string text;
                string letterLabel;
                LetterDef letterDef;
                LookTargets lookTargets;

                // Moving in
                if (relationshipProgress == PromotionStep.MoveIn)
                {
                    var defToLog = DefOfRPR.RPR_RomanticInteraction_AskToMoveIn;
                    extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationship_MoveInAccepted);
                    playLogEntry_Interaction = new PlayLogEntry_Interaction(defToLog, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(playLogEntry_Interaction);
                    text = ("RPR_LetterMovedIn").Translate(initiator.Named("INITIATOR"), recipient.Named("RECIPIENT"));
                    letterLabel = "RPR_LetterLabelMovedIn".Translate();
                    letterDef = LetterDefOf.PositiveEvent;
                    lookTargets = new LookTargets(initiator, recipient);
                    if (fromHangout)
                    {
                        Pawn pawn = ((initiator.genes.GetFirstGeneOfType<Gene_PsychicBonding>() != null) ? initiator : recipient);
                        Pawn arg = ((pawn == initiator) ? recipient : initiator);
                        text += "\n\n" + "LetterPsychicBondCreated".Translate(pawn.Named("BONDPAWN"), arg.Named("OTHERPAWN"));
                    }
                }
                // New lovers
                else
                {
                    var defToLog = DefOfRPR.RPR_RomanticInteraction_PsychicLovers;
                    if (fromHangout)
                    {
                        defToLog = InteractionDefOf.RomanceAttempt;
                        extraSentencePacks.Add(RulePackDefOf.Sentence_RomanceAttemptAccepted);
                    }
                    playLogEntry_Interaction = new PlayLogEntry_Interaction(defToLog, initiator, recipient, extraSentencePacks);
                    Find.PlayLog.Add(playLogEntry_Interaction);
                    RomanceWorker.GetNewLoversLetter(initiator, recipient, oldLoversAndFiances, oldLoversAndFiances2, fromHangout, out string letterText, out letterLabel, out letterDef, out lookTargets);
                    text = playLogEntry_Interaction.ToGameStringFromPOV(initiator);
                    if (!letterText.NullOrEmpty())
                    {
                        text = text + "\n\n" + letterText;
                    }
                }
                Find.LetterStack.ReceiveLetter(letterLabel, text, letterDef, lookTargets ?? ((LookTargets)initiator));
            }
        }
        //TODO: multiplier for lessen cheated on or make new thought
        public static void TryAddCheaterThought(Pawn pawn, Pawn cheater, float multiplier = 1f)
        {
            if (!pawn.Dead && pawn.needs?.mood != null)
            {
                Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.CheatedOnMe);
                thought_Memory.moodPowerFactor = multiplier;
                pawn.needs.mood?.thoughts.memories.TryGainMemory(thought_Memory, cheater);
            }
        }
        public static void TryAddDisappointedThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs?.mood != null)
            {
                Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(DefOfRPR.RPR_DateChoseSomeoneElse);
                thought_Memory.moodPowerFactor = 0.25f;
                pawn.needs.mood?.thoughts.memories.TryGainMemory(thought_Memory, cheater);
            }
        }
        public static void RemoveBrokeUpAndFailedRomanceThoughts(Pawn pawn, Pawn otherPawn)
        {
            if (pawn.needs?.mood != null)
            {
                pawn.needs.mood.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(ThoughtDefOf.BrokeUpWithMe, otherPawn);
                pawn.needs.mood.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(ThoughtDefOf.FailedRomanceAttemptOnMe, otherPawn);
                pawn.needs.mood.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(ThoughtDefOf.FailedRomanceAttemptOnMeLowOpinionMood, otherPawn);
                pawn.needs.mood.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(DefOfRPR.RPR_FlirtedFailed_Recipient, otherPawn);
                pawn.needs.mood.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(DefOfRPR.RPR_FlirtedFailed_RecipientMood, otherPawn);
            }
        }
        public static void ExpireCrush(Pawn pawn, Pawn otherPawn)
        {
            pawn.needs?.mood?.thoughts.memories.RemoveMemoriesOfDefWhereOtherPawnIs(DefOfRPR.RPR_Smitten, otherPawn);
            var compPsyche = pawn.compPsyche();
            compPsyche.Relationship.crushPawnIdNumber = -1;
            compPsyche.Relationship.crushEndTick = -1;
        }
        public static bool HasAvailablePartnerSlot(Pawn pawn)
        {
            return new HistoryEvent(pawn.GetHistoryEventForLoveRelationCountPlusOne(), pawn.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo();
        }
        private static readonly List<DirectPawnRelation> tmpExistingLovePartners = new List<DirectPawnRelation>();
        public static List<DirectPawnRelation> ExistingLovePartners(Pawn pawn, bool allowDead = true)
        {
            tmpExistingLovePartners.Clear();
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (LovePartnerRelationUtility.IsLovePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed || allowDead))
                {
                    tmpExistingLovePartners.Add(directRelations[i]);
                }
            }
            return tmpExistingLovePartners;
        }
        private static readonly List<DirectPawnRelation> tmpCommittedRelations = new List<DirectPawnRelation>();
        public static bool HasCommittedRelationship(Pawn pawn, Pawn otherPawn)
        {
            tmpCommittedRelations.Clear();
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (RelationshipDatabase.CommittedRelationsHash.Contains(directRelations[i].def))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
