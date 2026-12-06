using RimWorld;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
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
        //TODO: Mods that adds interaction between colonist-noncolonists should patch this to limit the rjw scanning for those pawns following settings
        //Currently left open because how rjw scanning should work with this and their own hookup settings are kind of unclear.
        //Wehn I decide it later this will need to be patched.
        public static bool CanSocialInteract(Pawn pawn, Faction faction)
        {
            if (pawn.Faction == null || pawn.Faction != faction) return false;
            return !pawn.HostileTo(faction);
        }
        // Either pawn forms relations through flirt.
        public static bool IsOurRelationFlow(Pawn pawn, Pawn other)
        {
            return FormsRelationsThroughFlirt(pawn) || FormsRelationsThroughFlirt(other);
        }
        public static bool FormsRelationsThroughFlirt(Pawn pawn)
        {
            if (pawn.compPsyche()?.Enabled != true) return false;
            if (pawn.IsColonist) return true;
            if (!pawn.IsPrisoner) return false; //Non-colonist non-prisoner pawns cannot form relationship
            if (RimpsycheRelationshipSettings.RPR_AllowRelationPrisonerPrisoner) return true;
            return RimpsycheRelationshipSettings.RPR_AllowRelationColonistPrisoner && CanSocialInteract(pawn, Faction.OfPlayer);
        }
        public static bool CanCreateRomanticRelation(Pawn first, Pawn second)
        {
            bool firstColonist = first.IsColonist;
            bool secondColonist = second.IsColonist;
            // Colonist <-> Colonist
            if (firstColonist && secondColonist)
            {
                //Quest pawns cannot create romance unless they are from refugee quest.
                List<QuestPart_ExtraFaction> extraFactionParts = Find.QuestManager.ExtraFactionQuestParts;
                for (int i = 0; i < extraFactionParts.Count; i++)
                {
                    QuestPart_ExtraFaction part = extraFactionParts[i];
                    if (part.extraFaction?.faction == null || part.quest.State != QuestState.Ongoing || part.quest.root == QuestScriptDefOf.Hospitality_Refugee) continue;
                    if (part.affectedPawns.Contains(first) || part.affectedPawns.Contains(second)) return false;
                }
                return true;
            }

            bool firstPrisoner = first.IsPrisoner;
            bool secondPrisoner = second.IsPrisoner;
            // Colonist <-> Prisoner
            if ((firstColonist && secondPrisoner) || (firstPrisoner && secondColonist)) return RimpsycheRelationshipSettings.RPR_AllowRelationColonistPrisoner;
            // Prisoner <-> Prisoner
            if (firstPrisoner && secondPrisoner) return RimpsycheRelationshipSettings.RPR_AllowRelationPrisonerPrisoner;

            return false;
        }
        public static bool AnyRomanticRelationExists(Pawn first, Pawn second)
        {
            var firstPsyche = first.compPsyche();
            if (firstPsyche == null) return LovePartnerRelationUtility.LovePartnerRelationExists(first, second); //No psyche: casual relations only form between psyche pawns, so committed ones are all there is.
            return AnyRomanticRelationExists(firstPsyche, second);
        }
        public static bool AnyRomanticRelationExists(CompPsyche firstPsyche, Pawn second) //Assumes the caller checked the null psyche.
        {
            return firstPsyche.TryGetRomanticRelationDef(second, out _);
        }
        // Faster check for Existing LovePartnerRelationship
        public static bool LovePartnerRelationExists(Pawn pawn, Pawn partner)
        {
            var compPsyche = pawn.compPsyche();
            if (compPsyche == null) return LovePartnerRelationUtility.LovePartnerRelationExists(pawn, partner);
            return LovePartnerRelationExists(compPsyche, partner);
        }
        public static bool LovePartnerRelationExists(CompPsyche pawnPsyche, Pawn partner) //Assumes the caller checked the null psyche.
        {
            if (pawnPsyche.TryGetRomanticRelationDef(partner, out var relationDef) && RelationshipDatabase.CommittedRelationsHash.Contains(relationDef))
                return true;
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
        public static void NotifyCasual(Pawn pawn1, Pawn pawn2, string textKey, string labelKey, bool positive)
        {
            var mode = RimpsycheRelationshipSettings.RPR_CasualNotification;
            if (mode == CasualNotificationMode.Off) return;
            if (!PawnUtility.ShouldSendNotificationAbout(pawn1) && !PawnUtility.ShouldSendNotificationAbout(pawn2)) return;
            TaggedString text = textKey.Translate(pawn1.Named("PAWN1"), pawn2.Named("PAWN2")).Resolve();
            if (mode == CasualNotificationMode.Message)
                Messages.Message(text, new LookTargets(pawn1, pawn2), positive ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent);
            else
                Find.LetterStack.ReceiveLetter(labelKey.Translate(), text, positive ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent, new LookTargets(pawn1, pawn2));
        }
        public static void MakeSweetHearts(Pawn initiator, Pawn recipient)
        {
            NotifyCasual(initiator, recipient, "RPR_MessageSweethearts", "RPR_LetterLabelSweethearts", true);
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
            initiator.compPsyche()?.Sexuality.IncrementRelationshipWith(recipient, 0f);
            recipient.compPsyche()?.Sexuality.IncrementRelationshipWith(initiator, 0f);
            initiator.compPsyche()?.Relationship.Notify_CasualRelationFormed(recipient);
            recipient.compPsyche()?.Relationship.Notify_CasualRelationFormed(initiator);
        }
        public static void MakeLoveBuddies(Pawn initiator, Pawn recipient)
        {
            NotifyCasual(initiator, recipient, "RPR_MessageLovebuddies", "RPR_LetterLabelLovebuddies", true);
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
            initiator.compPsyche()?.Sexuality.IncrementRelationshipWith(recipient, 0f);
            recipient.compPsyche()?.Sexuality.IncrementRelationshipWith(initiator, 0f);
            initiator.compPsyche()?.Relationship.Notify_CasualRelationFormed(recipient);
            recipient.compPsyche()?.Relationship.Notify_CasualRelationFormed(initiator);

            PlayLogEntry_Interaction playLogEntry_Interaction = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_BecameLovebuddies, initiator, recipient, null);
            Find.PlayLog.Add(playLogEntry_Interaction);
        }
        //Lovebuddy formation or Sweethearts to dates promotion.
        public static void PromoteAfterHookup(Pawn a, Pawn b)
        {
            var aPsyche = a.compPsyche();
            var bPsyche = b.compPsyche();
            if (aPsyche?.Enabled != true || bPsyche?.Enabled != true) return; //Sex mods' path may not check this.
            if (aPsyche.TryGetRomanticRelationDef(b, out var relationDef) && relationDef == DefOfRPR.RPR_Sweetheart)
            {
                MakeDates(a, b);
                Find.PlayLog.Add(new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_StartedDatingAfterHookup, a, b, null));
                return;
            }
            if (Rand.Chance(RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(a, b))) MakeLoveBuddies(a, b);
        }
        public static void MakeDates(Pawn initiator, Pawn recipient)
        {
            NotifyCasual(initiator, recipient, "RPR_MessageDating", "RPR_LetterLabelDating", true);
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
            initiator.relations.AddDirectRelation(DefOfRPR.RPR_Date, recipient);
            initiator.compPsyche()?.Sexuality.IncrementRelationshipWith(recipient, 0f);
            recipient.compPsyche()?.Sexuality.IncrementRelationshipWith(initiator, 0f);
            initiator.compPsyche()?.Relationship.Notify_CasualRelationFormed(recipient);
            recipient.compPsyche()?.Relationship.Notify_CasualRelationFormed(initiator);
            TryOfferJoinForRomance(initiator, recipient, "RPR_LetterJoinOfferDate");
        }
        public static void MakeLoveFriendsFromDate(Pawn initiator, Pawn recipient)
        {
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
            TryCullCasualRelations(initiator, out var culledA);
            TryCullCasualRelations(recipient, out var culledB);
            TryOfferJoinForRomance(initiator, recipient, "RPR_LetterJoinOfferLovefriend");

            PlayLogEntry_Interaction playLogEntry_Interaction = new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_MakeOfficial, initiator, recipient, [DefOfRPR.Sentence_RimpsycheRelationship_MakeOfficialAccepted]);
            Find.PlayLog.Add(playLogEntry_Interaction);

            if (!PawnUtility.ShouldSendNotificationAbout(initiator) && !PawnUtility.ShouldSendNotificationAbout(recipient)) return;
            RomanceWorker.GetNewLoversLetter(initiator, recipient, oldLoversAndFiances, oldLoversAndFiances2, false, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets);
            if (letterDef == LetterDefOf.PositiveEvent) letterLabel = "RPR_LetterLabelLovefriends".Translate();
            var sb = new StringBuilder(playLogEntry_Interaction.ToGameStringFromPOV(initiator));
            sb.Append("\n\n").Append("RPR_NeedDoubleBed".Translate(initiator.Named("PAWN1"), recipient.Named("PAWN2")).Resolve());
            if (!letterText.NullOrEmpty()) sb.Append("\n\n").Append(letterText);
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
            Find.LetterStack.ReceiveLetter(letterLabel, sb.ToString(), letterDef, lookTargets);
        }
        public enum PromotionStep: byte
        {
            OnlyBond = 0,
            MoveIn = 1,
            NewLovers = 2
        }
        public static void BondAsLovers(Pawn initiator, Pawn recipient)
        {
            PromotionStep step = Promote(initiator, recipient, out List<Pawn> exesA, out List<Pawn> exesB, out List<Pawn> culledA, out List<Pawn> culledB);

            // The postfix runs inside this call, finds the pair already partners, and stays silent.
            bool bonded = InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween(initiator, recipient);
            PlayLogEntry_Interaction asking = LogPromotion(initiator, recipient, step);

            if (!PawnUtility.ShouldSendNotificationAbout(initiator) && !PawnUtility.ShouldSendNotificationAbout(recipient)) return;
            if (step == PromotionStep.OnlyBond)
            {
                if (bonded) Find.LetterStack.ReceiveLetter("LetterPsychicBondCreatedLovinLabel".Translate(), "LetterPsychicBondCreatedLovinText".Translate(initiator.Named("BONDPAWN"), recipient.Named("OTHERPAWN")), LetterDefOf.PositiveEvent, new LookTargets(initiator, recipient));
            }
            else if (step == PromotionStep.MoveIn)
            {
                var sb = new StringBuilder("RPR_LetterMovedIn".Translate(initiator.Named("INITIATOR"), recipient.Named("RECIPIENT")).Resolve());
                var letterLabel = "RPR_LetterLabelMovedIn".Translate();
                if (bonded) sb.Append("\n\n").Append(BondParagraph(initiator, recipient));
                Find.LetterStack.ReceiveLetter(letterLabel, sb.ToString(), LetterDefOf.PositiveEvent, new LookTargets(initiator, recipient));
            }
            else
            {
                RomanceWorker.GetNewLoversLetter(initiator, recipient, exesA, exesB, false, out string letterText, out string letterLabel, out LetterDef letterDef, out var lookTargets);
                var sb = new StringBuilder(asking.ToGameStringFromPOV(initiator));
                if (!letterText.NullOrEmpty()) sb.Append("\n\n").Append(letterText);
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
                if (bonded) sb.Append("\n\n").Append(BondParagraph(initiator, recipient));
                Find.LetterStack.ReceiveLetter(letterLabel, sb.ToString(), letterDef, lookTargets);
            }
        }
        private static string BondParagraph(Pawn a, Pawn b)
        {
            Pawn bondPawn = a.genes?.GetFirstGeneOfType<Gene_PsychicBonding>() != null ? a : b;
            Pawn other = bondPawn == a ? b : a;
            return "LetterPsychicBondCreated".Translate(bondPawn.Named("BONDPAWN"), other.Named("OTHERPAWN")).Resolve();
        }
        public static void PromoteAfterExternalBond(Pawn initiator, Pawn recipient)
        {
            PromotionStep step = Promote(initiator, recipient, out List<Pawn> exesA, out List<Pawn> exesB, out List<Pawn> culledA, out List<Pawn> culledB);
            if (step == PromotionStep.OnlyBond) return;
            PlayLogEntry_Interaction entry = LogPromotion(initiator, recipient, step, true);
            if (!PawnUtility.ShouldSendNotificationAbout(initiator) && !PawnUtility.ShouldSendNotificationAbout(recipient)) return;
            if (step == PromotionStep.MoveIn)
            {
                // The caller sends its own bond letter, so no bond paragraph here.
                Find.LetterStack.ReceiveLetter("RPR_LetterLabelMovedIn".Translate(), "RPR_LetterMovedIn".Translate(initiator.Named("INITIATOR"), recipient.Named("RECIPIENT")), LetterDefOf.PositiveEvent, new LookTargets(initiator, recipient));
                return;
            }
            // The caller sends its own bond letter, so no bond paragraph here.
            RomanceWorker.GetNewLoversLetter(initiator, recipient, exesA, exesB, false, out string letterText, out string letterLabel, out LetterDef letterDef, out var lookTargets);
            var sb = new StringBuilder(entry.ToGameStringFromPOV(initiator));
            if (!letterText.NullOrEmpty()) sb.Append("\n\n").Append(letterText);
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
            Find.LetterStack.ReceiveLetter(letterLabel, sb.ToString(), letterDef, lookTargets);
        }

        public static PromotionStep Promote(Pawn initiator, Pawn recipient, out List<Pawn> exesA, out List<Pawn> exesB, out List<Pawn> culledA, out List<Pawn> culledB)
        {
            exesA = []; exesB = []; culledA = []; culledB = [];
            var existingLoveRelationshipdDef = LovePartnerRelationUtility.ExistingLoveRealtionshipBetween(initiator, recipient)?.def;
            if (existingLoveRelationshipdDef == null) //New committed relationship is created
            {
                RomanceWorker.BreakLoverAndFianceRelations(initiator, out exesA);
                RomanceWorker.BreakLoverAndFianceRelations(recipient, out exesB);
                RemoveBrokeUpAndFailedRomanceThoughts(initiator, recipient);
                RemoveBrokeUpAndFailedRomanceThoughts(recipient, initiator);
                for (int i = 0; i < exesA.Count; i++) TryAddCheaterThought(exesA[i], initiator);
                for (int j = 0; j < exesB.Count; j++) TryAddCheaterThought(exesB[j], recipient);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, recipient);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, recipient);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Date, recipient);
                initiator.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, recipient);
                initiator.relations.AddDirectRelation(PawnRelationDefOf.Lover, recipient);
                initiator.compPsyche()?.Sexuality.IncrementRelationshipWith(recipient, 0f);
                recipient.compPsyche()?.Sexuality.IncrementRelationshipWith(initiator, 0f);
                TryCullCasualRelations(initiator, out culledA);
                TryCullCasualRelations(recipient, out culledB);
                LovePartnerRelationUtility.TryToShareBed(initiator, recipient);
                TryOfferJoinForRomance(initiator, recipient, "RPR_LetterJoinOfferBond");
                return PromotionStep.NewLovers;
            }
            if (existingLoveRelationshipdDef == DefOfRPR.RPR_Lovefriend)
            {
                RemoveMemoryBothWays(initiator, recipient, DefOfRPR.RPR_MoveInDeclined);
                initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
                initiator.relations.AddDirectRelation(PawnRelationDefOf.Lover, recipient);
                LovePartnerRelationUtility.TryToShareBed(initiator, recipient);
                TryOfferJoinForRomance(initiator, recipient, "RPR_LetterJoinOfferBond");
                return PromotionStep.MoveIn;
            }
            return PromotionStep.OnlyBond;
        }
        public static void TryOfferJoinForRomance(Pawn a, Pawn b, string textKey)
        {
            for (int k = 0; k < 2; k++)
            {
                Pawn lodger = k == 0 ? a : b;
                Pawn other = k == 0 ? b : a;
                if (!lodger.IsQuestLodger() || !other.IsColonist || other.IsQuestLodger() || lodger.MapHeld == null) continue;
                List<Quest> quests = Find.QuestManager.QuestsListForReading;
                for (int q = 0; q < quests.Count; q++)
                {
                    if (quests[q].State != QuestState.Ongoing || quests[q].root != QuestScriptDefOf.Hospitality_Refugee) continue; //Only Refugee quest gets the offer. Other quest pawns should not have reached here anyway.
                    List<QuestPart> parts = quests[q].PartsListForReading;
                    for (int i = 0; i < parts.Count; i++)
                    {
                        if (parts[i] is not QuestPart_PawnJoinOffer offer || offer.pawn != lodger || offer.State != QuestPartState.Enabled) continue;
                        if (offer.letter != null && Find.LetterStack.LettersListForReading.Contains(offer.letter)) continue; //A letter already waiting.
                        string vanillaText = offer.letterText;
                        offer.letterText = textKey.Translate(lodger.Named("PAWN"), other.Named("PARTNER"), lodger.MapHeld.Parent.Named("MAP"));
                        offer.letterSent = false;
                        offer.SendLetter();
                        offer.letterText = vanillaText;
                        return;
                    }
                }
            }
        }
        //Makes room for a new committed partner.
        public static void BreakCommittedRelationsForNewPartner(Pawn pawn, out List<Pawn> exes)
        {
            RomanceWorker.BreakLoverAndFianceRelations(pawn, out exes);
        }
        public static void TryCullCasualRelations(Pawn pawn, out List<Pawn> culled)
        {
            culled = new List<Pawn>();
            if (HasAvailablePartnerSlot(pawn)) return;
            List<DirectPawnRelation> rels = pawn.relations.DirectRelations;
            var toRemove = new List<DirectPawnRelation>();
            for (int i = 0; i < rels.Count; i++)
            {
                if (RelationshipDatabase.NonCommittedRelationsHash.Contains(rels[i].def) && !rels[i].otherPawn.Destroyed)
                    toRemove.Add(rels[i]);
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                DirectPawnRelation rel = toRemove[i];
                var partner = rel.otherPawn;
                if (rel.def == DefOfRPR.RPR_Date) TryAddDisappointedThought(partner, pawn);
                pawn.relations.TryRemoveDirectRelation(rel.def, partner);
                pawn.compPsyche()?.Sexuality.ClampRelationshipWith(partner, 0.05f);
                partner.compPsyche()?.Sexuality.ClampRelationshipWith(pawn, 0.05f);
                culled.Add(partner);
            }

            //Also cull crush
            int crushId = RPR_FlirtUtility.GetCrushPawnIdNumber(pawn);
            if (crushId == -1) return;
            for (int i = 0; i < rels.Count; i++)
            {
                if (rels[i].otherPawn.thingIDNumber == crushId && RelationshipDatabase.CommittedRelationsHash.Contains(rels[i].def)) return;
            }
            pawn.needs?.mood?.thoughts.memories.RemoveMemoriesOfDef(DefOfRPR.RPR_Smitten);
            var relationship = pawn.compPsyche().Relationship;
            relationship.crushPawnIdNumber = -1;
            relationship.crushEndTick = -1;

        }
        private static PlayLogEntry_Interaction LogPromotion(Pawn initiator, Pawn recipient, PromotionStep step, bool isPsychic=false)
        {
            if (step == PromotionStep.OnlyBond) return null;
            var packs = new List<RulePackDef>();
            InteractionDef def;
            if (step == PromotionStep.NewLovers)
            {
                def = isPsychic? DefOfRPR.RPR_RomanticInteraction_PsychicLovers : InteractionDefOf.RomanceAttempt;
                if(!isPsychic) packs.Add(RulePackDefOf.Sentence_RomanceAttemptAccepted);
            }
            else
            {
                def = DefOfRPR.RPR_RomanticInteraction_AskToMoveIn;
                packs.Add(DefOfRPR.Sentence_RimpsycheRelationship_MoveInAccepted);
            }
            var entry = new PlayLogEntry_Interaction(def, initiator, recipient, packs);
            Find.PlayLog.Add(entry);
            return entry;
        }
        //Whether a committed partner minds the cheater sleeping with the newPartner
        //Compat patch point (Intimacy polycule precepts)
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool PartnerMindsAct(Pawn partner, Pawn cheater, Pawn newPartner)
        {
            if (ModsConfig.IdeologyActive && partner.Ideo?.HasPrecept(DefOfRPR.Lovin_FreeApproved) == true) return false;
            return true;
        }
        private const float InfidelityOpinionOffset = -45f;
        private const int InfidelityDurationTicks = 60 * 60000;
        private static readonly List<Pawn> tmpCheatedOn = [];
        /// <summary>
        /// Sex outside the relationship applies CheatedOnMe thought if the cheater has no free partner slot left and the new partner isn't one of their love partners.
        /// Love partners on the cheater's map get a lighter, shorter cheated on memory (-45 for 60 days instead of -70 for 120 days). It adds up with the affair thought's "seeing someone else" stage (-25) to -70.
        /// </summary>
        public static void ApplyCheating(Pawn cheater, Pawn newPartner)
        {
            if (LovePartnerRelationExists(cheater, newPartner)) return;
            if (HasAvailablePartnerSlot(cheater)) return;
            tmpCheatedOn.Clear();
            List<DirectPawnRelation> directRelations = cheater.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                Pawn other = directRelations[i].otherPawn;
                if (other == newPartner || other.Destroyed || other.Dead) continue;
                if (other.MapHeld != cheater.MapHeld) continue; // Partners away from the cheater's map don't find out. (Maybe expose this to settings?)
                if (!RelationshipDatabase.CommittedRelationsHash.Contains(directRelations[i].def)) continue;
                if (!PartnerMindsAct(other, cheater, newPartner)) continue;
                var memories = other.needs?.mood?.thoughts.memories;
                if (memories == null) continue;
                // One mood thought per cheater: each act renews it instead of stacking a second one.
                memories.RemoveMemoriesOfDefWhereOtherPawnIs(ThoughtDefOf.CheatedOnMe.thoughtToMake, cheater);
                var thought = (Thought_MemorySocial)ThoughtMaker.MakeThought(ThoughtDefOf.CheatedOnMe);
                thought.opinionOffset = InfidelityOpinionOffset;
                thought.durationTicksOverride = InfidelityDurationTicks;
                memories.TryGainMemory(thought, cheater);
                tmpCheatedOn.Add(other);
            }
            if (tmpCheatedOn.Count == 0) return;
            if (PawnUtility.ShouldSendNotificationAbout(cheater) || PawnUtility.ShouldSendNotificationAbout(newPartner))
            {
                List<string> partnerNames = new List<string>();
                for (int i = 0; i < tmpCheatedOn.Count; i++) partnerNames.Add(tmpCheatedOn[i].LabelShort);
                Messages.Message("RPR_MessageCheated".Translate(cheater.Named("CHEATER"), newPartner.Named("NEWPARTNER"), partnerNames.ToCommaList(useAnd: true).Named("PARTNERS")),
                    new LookTargets(cheater, newPartner), MessageTypeDefOf.NegativeEvent);
            }
            tmpCheatedOn.Clear();
        }
        public static void TryAddCheaterThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs?.mood != null)
            {
                pawn.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
        }
        public static void TryAddDisappointedThought(Pawn pawn, Pawn cheater)
        {
            if (!pawn.Dead && pawn.needs?.mood != null)
            {
                Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(DefOfRPR.RPR_DateChoseSomeoneElse);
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
            if (compPsyche == null) return;
            compPsyche.Relationship.crushPawnIdNumber = -1;
            compPsyche.Relationship.crushEndTick = -1;
        }
        public static bool HasAvailablePartnerSlot(Pawn pawn)
        {
            return new HistoryEvent(pawn.GetHistoryEventForLoveRelationCountPlusOne(), pawn.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo();
        }
    }
}
