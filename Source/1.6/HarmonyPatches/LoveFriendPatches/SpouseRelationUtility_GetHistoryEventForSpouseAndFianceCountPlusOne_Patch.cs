using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyAfter("rimworld.divineDerivative.romance")]
    [HarmonyPatch(typeof(SpouseRelationUtility), nameof(SpouseRelationUtility.GetHistoryEventForSpouseAndFianceCountPlusOne))]
    public static class SpouseRelationUtility_GetHistoryEventForSpouseAndFianceCountPlusOne_Patch
    {
        private static bool IsLoverOrLoveFriend(PawnRelationDef def)
        {
            Log.Message($"IsLoverOrLoveFriend called with {def.defName}");
            return def == PawnRelationDefOf.Lover || def == DefOfRPR.RPR_Lovefriend;
        }
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);

            var loverField = AccessTools.Field(typeof(PawnRelationDefOf), nameof(PawnRelationDefOf.Lover));
            var helper = AccessTools.Method(
                typeof(SpouseRelationUtility_GetHistoryEventForSpouseAndFianceCountPlusOne_Patch),
                nameof(IsLoverOrLoveFriend));
            var patched = false;

            for (int i = 0; i < codes.Count; i++)
            {
                if (!patched && codes[i].LoadsField(loverField) &&  i + 1 < codes.Count && codes[i + 1].opcode == OpCodes.Beq_S)
                {
                    patched = true;
                    var skipIncrement = (Label)codes[i + 1].operand;
                    yield return new CodeInstruction(OpCodes.Call, helper);
                    yield return new CodeInstruction(OpCodes.Brtrue_S, skipIncrement);
                    i++;
                    continue;
                }
                yield return codes[i];
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] SpouseRelationUtility.GetHistoryEventForSpouseAndFianceCountPlusOne: no Lover check found. Patch had no effect.");
        }
    }
}