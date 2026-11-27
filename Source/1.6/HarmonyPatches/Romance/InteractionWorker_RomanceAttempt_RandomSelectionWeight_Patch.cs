//using HarmonyLib;
//using RimWorld;
//using Verse;

//namespace Maux36.RimPsyche.Relationship
//{
//    [HarmonyPatchCategory("RPS_No_RPS")]
//    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
//    public static class InteractionWorker_RomanceAttempt_OpinionFactor_Patch
//    {
//        public static bool Prefix(Pawn initiator, Pawn recipient, ref float __result)
//        {
//            var compPsyche = initiator.compPsyche();
//            if (compPsyche?.Enabled == true)
//            {
//                if (compPsyche.Sexuality.NursingRebuffedMemory(recipient))
//                {
//                    __result = 0f;
//                    return false;
//                }
//            }
//            return true;
//        }
//    }
//}