using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //RPR takes over joy together that it can handle
    [HarmonyPatch(typeof(RomanticInteractionWorker_GetJoyTogether), "ExtraConditionSatisfied")]
    public static class RomanticInteractionWorker_GetJoyTogether_ExtraConditionSatisfied_Patch
    {
        public static void Postfix(ref bool __result, Pawn initiator, Pawn recipient, JoyGiverDef ___lastJoyGiver)
        {
            if (!__result) return;
            if (!RelationshipDatabase.JoyDateJoyGiversHash.Contains(___lastJoyGiver)) return;
            if (initiator.compPsyche()?.Enabled != true || recipient.compPsyche()?.Enabled != true) return;
            __result = RPR_InteractionUtility.CanHangoutNow(initiator, recipient)
                    && DefOfRPR.RPR_JoyDateHangout.Worker.SelectionWeight(initiator, recipient) > 0f;
        }
    }

    //postfix above already passed CanHangoutNow and SelectionWeight>0.
    [HarmonyPatch(typeof(RomanticInteractionWorker_GetJoyTogether), nameof(RomanticInteractionWorker_GetJoyTogether.TryExecute))]
    public static class RomanticInteractionWorker_GetJoyTogether_TryExecute_Patch
    {
        public static bool Prefix(ref bool __result, Pawn initiator, Pawn recipient, JoyGiverDef ___lastJoyGiver)
        {
            if (!RelationshipDatabase.JoyDateJoyGiversHash.Contains(___lastJoyGiver)) return true;
            if (initiator.compPsyche()?.Enabled != true || recipient.compPsyche()?.Enabled != true) return true;
            __result = DefOfRPR.RPR_JoyDateHangout.Worker.TryExecute(initiator, recipient, HangoutKind.Date);
            //TODO: revert on ROR 1.7 DLL update
            //if (__result)
            //    RomanticInteractionUtility.MakeInteractionBubble(initiator, recipient, RomanticInteractionDefOf.RomanceOnTheRim_Interaction_GetJoyTogether.Symbol);
            if (__result)
                MoteMaker.MakeInteractionBubble(initiator, recipient, ThingDefOf.Mote_Speech, HarmonyInit.GetJoyTogetherIcon);
            return false;
        }
    }
}
