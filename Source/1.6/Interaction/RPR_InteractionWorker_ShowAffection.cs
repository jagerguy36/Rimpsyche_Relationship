using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_ShowAffection : InteractionWorker
    {
        private const float BaseWeight = 0.01f; //Kind words == 0.01
        private const float PullStrength = 2f;
        private const int AffectionCalmTicks = 30000; //calm for half a day
        private const int AffectionCalmExpireTicks = 60000; //calm expires in a day
        private const int LongingStartTicks = 60000;
        private const int LongingFullTicks = 4 * 60000; //four days
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche?.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche?.Enabled != true) return 0f;

            if (initPsyche.IsBusy) return 0f;
            if (reciPsyche.IsBusy) return 0f;

            // Same as Checking LovePartnerRelationsExist. Since we have compPsyche here this shuld be faster I think?
            if (!RPR_Utility.LovePartnerRelationExists(initPsyche, recipient)) return 0f;
            if (recipient.relations.OpinionOf(initiator) < -25f) return 0f;
            //Base weight
            float weight = BaseWeight * Mathf.Lerp(0.1f, 1f, Mathf.InverseLerp(0f, 60f, initiator.relations.OpinionOf(recipient)));
            // Activity pull factor
            var scheduleFactor = RPR_InteractionUtility.PawnHangoutScheduleFactor(initiator) * RPR_InteractionUtility.PawnHangoutScheduleFactor(recipient); //0~0.8~1 * 0~0.8~1
            if (scheduleFactor <= 0f) return weight;
            float recencyCalm = Mathf.InverseLerp(AffectionCalmTicks, AffectionCalmExpireTicks, initPsyche.Relationship.GetTickSinceLastRomanticInteractionWith(recipient));
            Log.Message($"ShowAffection baseweight: {weight} recencyCalm: {recencyCalm}");
            if (recencyCalm <= 0f) return weight;
            Log.Message("ShowAffection calculating pull");
            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient)) return weight;
            float datePull = RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche) ? 0f : DatePullWeight(initiator, recipient);
            float pull = Mathf.Max(datePull, HookupPullWeight(initiator, recipient));
            if (pull <= 0f) return weight;
            Log.Message($"ShowAffection Considered pull. recencyCalm:{recencyCalm} | pull:{pull} | scheduleFactor:{scheduleFactor} | FinalWeight: {weight + (PullStrength * recencyCalm * pull * scheduleFactor)}");
            //They can do activities, and they have not interacted in a while
            return weight + (PullStrength * recencyCalm * pull * scheduleFactor);
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            initPsyche.Relationship.RegisterRomanceInteraction(recipient);
            reciPsyche.Relationship.RegisterRomanceInteraction(initiator);

            // A strained couple: "not now". No penalty, and no connection recorded.
            var reciOpinion = recipient.relations.OpinionOf(initiator);
            if (reciOpinion <= 0f)
            {
                Log.Message("Case 1");
                var affectionReceived = Rand.Chance(Mathf.InverseLerp(-25f, 0f, reciOpinion));
                ShowAffection(initiator, recipient, extraSentencePacks, affectionReceived);
                return;
            }
            // Too busy to do Anything else
            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient))
            {
                Log.Message("Case 2");
                ShowAffection(initiator, recipient, extraSentencePacks);
                return;
            }
            Log.Message($"date pull: {DatePullWeight(initiator, recipient)}");
            //Deconstructed CanHangoutNow cause CanEverDoActivitiesNow gets checked first
            if (!RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche)
                && Rand.Chance(DatePullWeight(initiator, recipient))
                && initiator.CanReserve(recipient) && recipient.CanReserve(initiator)
                && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, HangoutKind.Date))
            {
                Log.Message($"Case 3");
                InteractionDef logDef = DefOfRPR.RPR_RomanticInteraction_AffectionDate;
                Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, initiator, recipient, extraSentencePacks));
                return;
            }
            // Initiator -> Recipient, so not WantsAndCanDoLovin
            if (RPR_LovinUtility.CanHookupNow(initiator, recipient) && RPR_LovinUtility.NeedyForHookup(initiator) && Rand.Chance(HookupChance(initiator, recipient)) && RPR_InteractionUtility.TryExecuteHookup(initiator, recipient))
            {
                Log.Message($"Case 4");
                InteractionDef logDef = DefOfRPR.RPR_RomanticInteraction_AffectionHookup;
                Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, initiator, recipient, extraSentencePacks));
                return;
            }
            Log.Message("Case 5");
            ShowAffection(initiator, recipient, extraSentencePacks);
        }

        private static void ShowAffection(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, bool positive = true)
        {
            InteractionDef logDef;
            if (positive)
            {
                logDef = DefOfRPR.RPR_RomanticInteraction_Affection;
                //ROR kiss and pillow talk gives around 0.007.
                initiator.compPsyche().Sexuality.IncrementRelationshipWith(recipient, 0.007f);
                recipient.compPsyche().Sexuality.IncrementRelationshipWith(initiator, 0.007f);
                RPR_Utility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_AffectionateMoment, 1f);
                RPR_Utility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_AffectionateMoment, 1f);
            }
            else
            {
                logDef = DefOfRPR.RPR_RomanticInteraction_AffectionStrained;
            }
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, initiator, recipient, extraSentencePacks));
        }
        public static float DatePullWeight(Pawn initiator, Pawn recipient) //0~1
        {
            var sinceTick = RPR_InteractionUtility.TicksSinceLastDateWith(initiator, recipient);
            float longing = Mathf.InverseLerp(LongingStartTicks, LongingFullTicks, sinceTick);
            return longing * longing;
        }
        public static float HookupPullWeight(Pawn initiator, Pawn recipient) //0~0.25
        {
            float urgency = HookupUrgency(initiator);
            if (urgency <= 0f) return 0f;
            if (!RPR_LovinUtility.CanHookupNow(initiator, recipient)) return 0f;
            float drive = RPR_LovinUtility.SoftSexdriveFactor(initiator);
            return 0.25f * Mathf.Clamp01(urgency * urgency * drive);
        }
        // 0 when not needy, 1 at frustrated. !Sex mods patch point
        public static float HookupUrgency(Pawn pawn) //0~1
        {
            return Mathf.InverseLerp(0.5f, 0f, RPR_LovinUtility.GetSexNeed(pawn)); //Needy at 0.5 (36H past cooldown at prime), frustrated at 0 (72H)
        }
        private static float HookupChance(Pawn initiator, Pawn recipient) //0 ~ 0.56 at drive 1
        {
            var result = AskHookupChance(initiator) * AcceptHookupChance(recipient);
            Log.Message($"{initiator.LabelShort} -> {recipient.LabelShort} HookupChance: {result}");
            return result;
        }
        private static float AskHookupChance(Pawn pawn) //0 ~ 0.7 at drive 1
        {
            float drive = RPR_LovinUtility.SoftSexdriveFactor(pawn);
            float urgency = HookupUrgency(pawn);
            var result = Mathf.Clamp01(0.7f * urgency * urgency * drive);
            Log.Message($"{pawn.LabelShort} AskHookupChance: {result}");
            return result;
        }
        private static float AcceptHookupChance(Pawn pawn) //0.6 ~ 0.8 at drive 1
        {
            var result = 0.8f * Mathf.Clamp01(RPR_LovinUtility.ReceptiveFactor(pawn));
            Log.Message($"{pawn.LabelShort} AcceptHookupChance: {result}");
            return result;
        }
    }
}