using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    //Interaction only for x, SH, LB, D as LF+ gets flagged by LovePartnerRelationExists check in RandomSelectionWeight.
    //LF+ shuld get their own version of Flirt(Affection) with different set of requirements and chances.
    public class RPR_InteractionWorker_Flirt : InteractionWorker
    {
        private const float flirthMaxOpinion = 80f;
        public const int TryRomanceCooldownTicks = 5*60000; //five days instead of vanilla quadrum
        public const float CrushRebuffTolerance = 0.3f; //Max rebuff tolerance (0.6) + CrushRebuffTolerance must stay below 1.
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche?.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche?.Enabled != true) return 0f;

            if (initPsyche.IsBusy) return 0f;
            if (reciPsyche.IsBusy) return 0f;

            //Their casual relation went nowhere
            if (initPsyche.Relationship.WentNowhereWith(recipient)) return 0f;

            //Base flirt chance
            float baseRomanceSelectionChance = RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient);
            if (baseRomanceSelectionChance == 0f) return 0f; //Needs to be abe to do vanilla romance to flirt at least.

            //RainCheck
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
            {
                //Log.Message($"{initiator.LabelShort}<->{recipient.LabelShort} has raincheck");
                if (RPR_InteractionUtility.CanHangoutNow(initiator, recipient))
                {
                    //Log.Message($"==================Has raincheck. Raincheck boost triggered");
                    return 20f;
                }
                //Log.Message($"Cannot do it now");
            }

            //FlirtPacing
            float recencyFactor = RPR_FlirtUtility.GetRecencyFactor(initPsyche.Relationship.TicksSinceLastFlirt);
            if (recencyFactor == 0f) return 0f;

            //Crush strength
            float crushStrength = 0f;
            int crushId = RPR_FlirtUtility.GetCrushPawnIdNumber(initiator, initPsyche);
            bool crushOnRecipient = crushId == recipient.thingIDNumber;
            if (crushId != -1)
            {
                float ticksLeft = initPsyche.Relationship.crushEndTick - Find.TickManager.TicksGame;
                crushStrength = Mathf.InverseLerp(0f, (1f - DefOfRPR.RPR_Smitten.lerpOpinionToZeroAfterDurationPct) * DefOfRPR.RPR_Smitten.DurationTicks, ticksLeft); //1 until the last 30%, then down to 0
            }
            //Recovering from rejection
            if (initPsyche.Sexuality.NursingRebuffedMemory(recipient, crushOnRecipient ? CrushRebuffTolerance * crushStrength : 0f)) return 0f;

            var initFlirtSelectionChance = RPR_FlirtUtility.AdjustSelectionWeightMaxOpinion(flirthMaxOpinion, baseRomanceSelectionChance, initiator.relations.OpinionOf(recipient));
            //Relationship based chance factor
            float relationMult = 0.4f;
            if (initPsyche.TryGetRomanticRelationDef(recipient, out var relationDef) && !RPR_InteractionUtility.ActivitiesOnCoolDown(initPsyche, reciPsyche))
            {
                if (relationDef == DefOfRPR.RPR_Lovebuddy) relationMult = 0.5f;
                else if (relationDef == DefOfRPR.RPR_Sweetheart) relationMult = 1.3f;
                else if (relationDef == DefOfRPR.RPR_Date) relationMult = 1.3f;
            }
            else
                relationMult *= RPR_FlirtUtility.DevelopingRelationshipPressureFactor(initiator, recipient, 0f);
            
            //Crush based chance factor. Fades with the smitten opinion: full until the memory starts fading, 1 at its end
            float crushFactor = 1f;
            if (crushId != -1)
            {
                if (crushOnRecipient) crushFactor = 1f + 0.75f * crushStrength; //More likely to flirt with the crush (1.75 -> 1)
                else crushFactor = 1f - 0.9f * crushStrength; //Less likely to flirt with someone other than the crush (0.1 -> 1)
            }
            //Log.Message($"{initiator.LabelShort}->{recipient.LabelShort} | baseRomanceSelectionChance: {baseRomanceSelectionChance} | initFlirtSelectionChance: {initFlirtSelectionChance} | recency: {recencyFactor} | relationMult: {relationMult} | crushFactor: {crushFactor} | SelectionChance: {initFlirtSelectionChance * recencyFactor * relationMult * crushFactor}");

            return initFlirtSelectionChance * recencyFactor * relationMult * crushFactor * RimpsycheRelationshipSettings.RPR_FlirtChance;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            bool ordered = RPR_InteractionUtility.IsOrderedToRomance(initiator, recipient);
            if (ordered)
            {
                initiator.relations.romanceEnableTick = Find.TickManager.TicksGame + TryRomanceCooldownTicks;
            }
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();

            //Bailout 
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true)
            {
                initPsyche?.Relationship.RegisterRomanceInteraction(recipient);
                reciPsyche?.Relationship.RegisterRomanceInteraction(initiator);
                if (Rand.Chance(InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, 1f)))
                    RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood, DefOfRPR.RPR_RomanticInteraction_SweetFlirt);
                else
                    RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, DefOfRPR.RPR_RomanticInteraction_SweetFlirt);
                return;
            }

            //Register
            initPsyche.Relationship.RegisterRomanceInteraction(recipient);
            reciPsyche.Relationship.RegisterRomanceInteraction(initiator);

            //Raincheck
            if (RPR_InteractionUtility.TryRedeemRaincheck(initiator, initPsyche, recipient, reciPsyche, extraSentencePacks)) return;

            //Flirt
            RPR_FlirtUtility.Notify_Flirted(initPsyche, reciPsyche);
            (float sweetScore, float steamyScore) = RPR_FlirtUtility.GetApproachScores(initiator, initPsyche, recipient, out int convoCount);
            var spontaneityFactor = 0.15f * (1f + initPsyche.Personality.GetPersonality(PersonalityDefOf.Rimpsyche_Spontaneity)) * Rand.Range(-1f, 1f);
            //Log.Message($"{initiator.LabelShort}->{recipient.LabelShort} | sweetScore: {sweetScore} | steamyScore: {steamyScore} | spontaneityFactor: {spontaneityFactor}");

            //Decide Sweet vs Steamy
            bool isSweet = steamyScore <= 0f || steamyScore < sweetScore + spontaneityFactor;
            if (!ordered && isSweet && (convoCount < 4 || sweetScore <= 0f))
            {
                RPR_Utility.GiveMemorySocial(initiator, recipient, DefOfRPR.RPR_CaughtMyEye);
                Find.PlayLog.Add(new PlayLogEntry_Interaction(DefOfRPR.RPR_RomanticInteraction_Glance, initiator, recipient, extraSentencePacks));
                return;
            }
            reciPsyche.Sexuality.LearnOrientationOf(initiator);
            if (ordered) initPsyche.Sexuality.LearnOrientationOf(recipient);
            else initPsyche.Sexuality.IncrementRelationshipWith(recipient, 0f);
            InteractionDef logDef = isSweet ? DefOfRPR.RPR_RomanticInteraction_SweetFlirt : DefOfRPR.RPR_RomanticInteraction_SteamyFlirt;

            float chance = RPR_FlirtUtility.GetFlirtSuccessChance(initiator, recipient, reciPsyche, isSweet, out PawnRelationDef relationDef);
            float failLine = chance;
            bool established = false;
            int failureMode = 0; //0: Normal, 1: Gentle 2: Fizzle
            // An existing relationship or a crush softens failure.
            if (relationDef == DefOfRPR.RPR_Date)
            {
                failLine = 0.5f + 0.5f * chance;
                failureMode = 2;
                established = true;
            }
            else if (relationDef == DefOfRPR.RPR_Sweetheart)
            {
                if (isSweet)
                {
                    failLine = 0.5f + 0.5f * chance;
                    failureMode = 2;
                }
                else failureMode = 1;
                established = true;
            }
            else if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                if (!isSweet)
                {
                    failLine = 0.5f + 0.5f * chance;
                    failureMode = 1;
                }
                established = true;
            }
            bool reciSmitten = RPR_FlirtUtility.GetCrushPawnIdNumber(recipient) == initiator.thingIDNumber;
            if (reciSmitten)
            {
                failLine = 0.5f + 0.5f * chance;
                failureMode = 2;
            }
            // Extreme success chance: half by default, full when the relation is about this approach.
            float extremeShare = 0.5f;
            if (isSweet)
            {
                if (relationDef == DefOfRPR.RPR_Date || relationDef == DefOfRPR.RPR_Sweetheart || reciSmitten) extremeShare = 1f;
            }
            else
            {
                if (relationDef == DefOfRPR.RPR_Date || relationDef == DefOfRPR.RPR_Lovebuddy) extremeShare = 1f;
                else
                {
                    if (reciSmitten) extremeShare += 0.25f;
                    if (RPR_LovinUtility.WasEverPhysical(initiator, initPsyche, recipient)) extremeShare += 0.25f;
                    if (RimpsycheRelationshipSettings.RPR_HookupGenderDiff && recipient.gender == Gender.Male) extremeShare += 0.25f;
                    if (extremeShare > 1f) extremeShare = 1f;
                }
            }
            float extremeLine = extremeShare * chance;

            float rand = Rand.Value;
            //Log.Message($"{initiator.LabelShort}->{recipient.LabelShort} | sweet? {isSweet} | rand: {rand} / extremeLine: {extremeLine} | chance: {chance} | failLine: {failLine} | failureMode: {failureMode}");

            //Failure Case
            if ((failLine < 1f && rand >= failLine) || (!isSweet && !RPR_LovinUtility.RecipientWillingForSteamy(initiator, recipient)))
            {
                //A no right after a yes is gentle.
                if (failureMode == 0 && initiator.needs.mood != null)
                {
                    var memories = initiator.needs.mood.thoughts.memories.Memories;
                    int newestAge = int.MaxValue;
                    bool newestIsYes = false;
                    //Find the latest Flirt or rebuff memory
                    for (int i = 0; i < memories.Count; i++)
                    {
                        var mem = memories[i];
                        if (mem.otherPawn != recipient) continue;
                        bool yes = RelationshipDatabase.SoftenRejectionThoughtsHash.Contains(mem.def.shortHash);
                        if (!yes && !RimpsycheDatabase.RebuffThoughtHash.Contains(mem.def.shortHash)) continue;
                        if (mem.age > newestAge) continue;
                        newestAge = mem.age;
                        newestIsYes = yes;
                    }
                    if (newestIsYes) failureMode = 1;
                }
                if (failureMode == 2) RPR_FlirtUtility.ResolveFizzle(initiator, recipient, extraSentencePacks, logDef);
                else if (failureMode == 1) RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, logDef, 0.5f);
                else RPR_FlirtUtility.ResolveFailure(initiator, recipient, extraSentencePacks, logDef);
                return;
            }

            //Extreme Success. Hookup if steamy, start a relation or progress it if sweet, otherwise go out.
            RulePackDef sentence = (extremeLine >= 1f || rand < extremeLine)
                ? ExtremeSuccess(isSweet, established, relationDef, initiator, initPsyche, recipient, reciPsyche)
                : DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;

            RPR_FlirtUtility.ResolveSuccess(initiator, recipient, extraSentencePacks, sentence, logDef);
        }
        private static RulePackDef ExtremeSuccess(bool isSweet, bool established, PawnRelationDef relationDef, Pawn init, CompPsyche initPsyche, Pawn reci, CompPsyche reciPsyche)
        {
            if (!isSweet) return RPR_FlirtUtility.TryHookupOrGood(init, initPsyche, reci, reciPsyche);
            if (!established) //Pawns without transient romance relations
            {
                if (!RPR_Utility.CanCreateRomanticRelation(init, reci)) //Pawns who can't create a relationship never start one.
                    return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedGood;
                if (RPR_LovinUtility.WasEverPhysical(init, initPsyche, reci)) //A pair who had lovin goes straight to Date instead of Sweethearts.
                {
                    RPR_Utility.MakeDates(init, reci);
                    return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedStartedDating;
                }
                RPR_Utility.MakeSweetHearts(init, reci);
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedSweetheart;
            }
            //Lovebuddies becomes dates after sweet extreme success
            if (relationDef == DefOfRPR.RPR_Lovebuddy)
            {
                RPR_Utility.MakeDates(init, reci);
                return DefOfRPR.Sentence_RimpsycheRelationship_FlirtedStartedDating;
            }
            return RPR_FlirtUtility.TryHangoutOrRaincheck(init, initPsyche, reci, reciPsyche);
        }
    }
}
//Hard shutdown:
// If some attempt has gone on for multiple times and failed, see if they should do hard shutdown
// {
//     // Give: "Shut me down" opinion (harsh for a few days, lower to -3~-5, last about a year). Prevents getting smitten opinion.
//     // Log accordingly (Init tried to make a move, reci made it clear reci had no interest in init, shutting init down completely.)
//     return;
// }
