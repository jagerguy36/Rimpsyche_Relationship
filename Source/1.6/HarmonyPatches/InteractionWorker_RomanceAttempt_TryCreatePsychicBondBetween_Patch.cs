using HarmonyLib;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.TryCreatePsychicBondBetween)]
    public class InteractionWorker_RomanceAttempt_TryCreatePsychicBondBetween_Patch
    {
        public static void Postfix(bool __result, Pawn initiator, Pawn recipient)
        {
            if (!__result) return;
            //RPR_Utility.PromoteAfterExternalBond(initiator, recipient);
        }
    }
}