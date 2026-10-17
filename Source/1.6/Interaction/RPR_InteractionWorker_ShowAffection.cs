using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_ShowAffection : InteractionWorker
    {
        private const float BaseWeight = 0.05f; //Kind words == 0.01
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

            if (!initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef)) return 0f;
            if (RelationshipDatabase.NonCommittedRelationsHash.Contains(relationDef)) return 0f;
            if (recipient.relations.OpinionOf(initiator) < -25f) return 0f;
            //Base weight
            float weight = BaseWeight * Mathf.Lerp(0.1f, 1f, Mathf.InverseLerp(0f, 60f, initiator.relations.OpinionOf(recipient)));
            // Activity pull factor
            var scheduleFactor = RPR_InteractionUtility.PawnHangoutScheduleFactor(initiator) * RPR_InteractionUtility.PawnHangoutScheduleFactor(initiator); //0~0.8~1 * 0~0.8~1
            if (scheduleFactor <= 0f) return weight;
            float recencyCalm = Mathf.InverseLerp(AffectionCalmTicks, AffectionCalmExpireTicks, initPsyche.Relationship.GetTickSinceLastRomanticInteractionWith(recipient));
            if (recencyCalm <= 0f) return weight;
            float pull = Mathf.Max(DatePullWeight(initiator, recipient), HookupPullWeight(initiator));
            if (pull <= 0f) return weight;
            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient)) return weight;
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
                var affectionReceived = Rand.Value < Mathf.InverseLerp(-25f, 0f, reciOpinion);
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
            if (Rand.Value < DirectHookupChance(initiator, recipient) && RPR_InteractionUtility.TryExecuteHookup(initiator, recipient))
            {
                Log.Message($"Case 3");
                RPR_InteractionUtility.NotifyActivityGiven(initPsyche, reciPsyche);
                InteractionDef logDef = DefOfRPR.RPR_RomanticInteraction_AffectionHookup;
                Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, initiator, recipient, extraSentencePacks));
                return;
            }
            Log.Message($"date pull: {DatePullWeight(initiator, recipient)}");
            if (Rand.Value < DatePullWeight(initiator, recipient) && RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, true))
            {
                Log.Message($"Case 4");
                RPR_InteractionUtility.NotifyActivityGiven(initPsyche, reciPsyche);
                InteractionDef logDef = DefOfRPR.RPR_RomanticInteraction_AffectionDate;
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
                //RPR_Utility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_AffectionateMoment, 1f);
                //RPR_Utility.GiveMemorySocial(recipient, initiator, DefOfRPR.RPR_AffectionateMoment, 1f);
            }
            else
            {
                logDef = DefOfRPR.RPR_RomanticInteraction_AffectionStrained;
            }
            Find.PlayLog.Add(new PlayLogEntry_Interaction(logDef, initiator, recipient, extraSentencePacks));
        }
        public static float DatePullWeight(Pawn initiator, Pawn recipient) //0~1
        {
            var sinceTick = RPR_InteractionUtility.TicksSinceLastHangoutWith(initiator, recipient);
            return Mathf.InverseLerp(LongingStartTicks, LongingFullTicks, sinceTick);
        }
        //TODO: RJW, Intimacy needs patching
        public static float HookupPullWeight(Pawn initiator) //0~0.75
        {
            return 0.75f * Mathf.InverseLerp(0.5f, 0.1f, RPR_LovinUtility.GetSexNeed(initiator));
        }
        private static float DirectHookupChance(Pawn initiator, Pawn recipient) //0 ~ 0.6
        {
            return StraghtToHookupInitiatedChance(initiator) * StraghtToHookupAcceptanceChance(recipient);
        }
        //TODO: RJW, Intimacy needs patching
        private static float StraghtToHookupInitiatedChance(Pawn pawn)
        {
            var sexNeed = RPR_LovinUtility.GetSexNeed(pawn);
            if (sexNeed < 0.5f) return 0.4f - 0.6f * sexNeed;
            return 0.2f - 0.2f * sexNeed;
        }
        private static float StraghtToHookupAcceptanceChance(Pawn pawn)
        {
            var sexNeed = RPR_LovinUtility.GetSexNeed(pawn);
            if (sexNeed < 0.8f) return 0.8f - 0.5f * sexNeed;
            return 2f - 2f * sexNeed;
        }
    }
}