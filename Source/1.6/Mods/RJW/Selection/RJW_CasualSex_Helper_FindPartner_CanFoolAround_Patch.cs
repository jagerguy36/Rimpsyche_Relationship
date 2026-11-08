using HarmonyLib;
using rjw;
using rjw.Modules.Attraction;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(CasualSex_Helper), nameof(CasualSex_Helper.FindPartner))]
    public static class RJW_CasualSex_Helper_FindPartner_CanFoolAround_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var canFoolAround = AccessTools.Method(typeof(AttractionUtility), nameof(AttractionUtility.CanFoolAround), [typeof(Pawn), typeof(bool)]);
            var canLookForCasualPartner = AccessTools.Method(typeof(RJW_CasualSex_Helper_FindPartner_CanFoolAround_Patch), nameof(CanLookForCasualPartner));
            bool patched = false;
            foreach (var code in instructions)
            {
                if (!patched && code.Calls(canFoolAround))
                {
                    code.operand = canLookForCasualPartner;
                    patched = true;
                }
                yield return code;
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] RJW CasualSex_Helper.FindPartner: no CanFoolAround call found. Patch had no effect.");
        }
        public static bool CanLookForCasualPartner(Pawn pawn, bool assumeInRelationship)
        {
            // Pawns whose candidates RJW_CasualSex_Helper_FindPartner_Patch limits to partners.
            var hasOnlyLovebuddiesLeft = RimpsycheRelationshipSettings.RPR_RJW_IntegrateSelection && !xxx.is_nympho(pawn) && RPR_Utility.FormsRelationsThroughFlirt(pawn);
            return AttractionUtility.CanFoolAround(pawn, assumeInRelationship) || hasOnlyLovebuddiesLeft;
        }
    }
}
