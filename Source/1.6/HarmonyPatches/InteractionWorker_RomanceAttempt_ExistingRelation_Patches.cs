//using HarmonyLib;
//using RimWorld;
//using System.Collections.Generic;
//using System.Reflection.Emit;
//using Verse;

//namespace Maux36.RimPsyche.Relationship
//{
//    //No partner penalty between pawns with romantic relationships
//    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
//    public static class InteractionWorker_RomanceAttempt_RandomSelectionWeight_ExistingRelation_Patch
//    {
//        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
//        {
//            var doerWillingToDo = AccessTools.Method(typeof(IdeoUtility), nameof(IdeoUtility.DoerWillingToDo), [typeof(HistoryEvent)]);
//            bool patched = false;
//            foreach (var code in instructions)
//            {
//                yield return code;
//                if (!patched && code.Calls(doerWillingToDo))
//                {
//                    yield return new CodeInstruction(OpCodes.Ldarg_1); // initiator
//                    yield return new CodeInstruction(OpCodes.Ldarg_2); // recipient
//                    yield return CodeInstruction.Call(typeof(InteractionWorker_RomanceAttempt_RandomSelectionWeight_ExistingRelation_Patch), nameof(WillingOrInRelation));
//                    patched = true;
//                }
//            }
//            if (!patched)
//                Log.Error("[Rimpsyche - Relationship] InteractionWorker_RomanceAttempt.RandomSelectionWeight: no DoerWillingToDo call found. Patch had no effect.");
//        }
//        public static bool WillingOrInRelation(bool willing, Pawn pawn, Pawn other) => willing || RPR_Utility.AnyRomanticRelationExists(pawn, other);
//    }

//    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "PartnerFactor")]
//    public static class InteractionWorker_RomanceAttempt_PartnerFactor_ExistingRelation_Patch
//    {
//        public static bool Prefix(ref float __result, Pawn initiator, Pawn recipient)
//        {
//            if (!RPR_Utility.AnyRomanticRelationExists(recipient, initiator)) return true;
//            __result = 1f;
//            return false;
//        }
//    }
//}
