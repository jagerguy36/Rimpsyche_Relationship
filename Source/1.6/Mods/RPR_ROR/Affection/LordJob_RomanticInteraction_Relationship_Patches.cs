using HarmonyLib;
using RomanceOnTheRim;
using System;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //One lord job per interaction, so both pawns are handled here.
    [HarmonyPatch(typeof(LordJob_RomanticInteraction), "ApplyPartialOutcome")]
    public static class LordJob_RomanticInteraction_ApplyPartialOutcome_Patch
    {
        private static readonly Func<LordJob_RomanticInteraction, int> GetInteractionDuration =
            (Func<LordJob_RomanticInteraction, int>)Delegate.CreateDelegate(
                typeof(Func<LordJob_RomanticInteraction, int>),
                AccessTools.PropertyGetter(typeof(LordJob_RomanticInteraction), "InteractionDuration"));

        public static void Postfix(LordJob_RomanticInteraction __instance, Pawn ___Initiator, Pawn ___Recipient, int ___StartInteractionTick)
        {
            if (!__instance.Interacted) return;
            var initPsyche = ___Initiator.compPsyche();
            var reciPsyche = ___Recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return;
            float amount = 0.02f * Mathf.Clamp01((Find.TickManager.TicksGame - ___StartInteractionTick) / (float)GetInteractionDuration(__instance));
            initPsyche.Sexuality.IncrementRelationshipWith(___Recipient, amount);
            reciPsyche.Sexuality.IncrementRelationshipWith(___Initiator, amount);
        }
    }

    [HarmonyPatch(typeof(LordJob_RomanticInteraction), "ApplyFinishOutcome")]
    public static class LordJob_RomanticInteraction_ApplyFinishOutcome_Patch
    {
        private static readonly Func<LordJob_RomanticInteraction, float> GetRomanceNeedGainFromInteraction =
            (Func<LordJob_RomanticInteraction, float>)Delegate.CreateDelegate(
                typeof(Func<LordJob_RomanticInteraction, float>),
                AccessTools.PropertyGetter(typeof(LordJob_RomanticInteraction), "RomanceNeedGainFromInteraction"));

        public static void Postfix(LordJob_RomanticInteraction __instance, Pawn ___Initiator, Pawn ___Recipient)
        {
            if (!__instance.Interacted) return;
            var initPsyche = ___Initiator.compPsyche();
            var reciPsyche = ___Recipient.compPsyche();
            if (initPsyche?.Enabled != true || reciPsyche?.Enabled != true) return;
            float amount = 0.02f * GetRomanceNeedGainFromInteraction(__instance);
            initPsyche.Sexuality.IncrementRelationshipWith(___Recipient, amount);
            reciPsyche.Sexuality.IncrementRelationshipWith(___Initiator, amount);
        }
    }
}
