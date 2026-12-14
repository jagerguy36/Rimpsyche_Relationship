using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.IsLovePartnerRelation))]
    public static class LovePartnerRelationUtility_IsLovePartnerRelation_Patch
    {
        public static void Postfix(PawnRelationDef relation, ref bool __result)
        {
            if (__result) return;
            __result = (relation == DefOfRPR.RPR_Lovefriend);
        }
    }

    [HarmonyPatch(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists))]
    public static class LovePartnerRelationUtility_LovePartnerRelationExists_Patch
    {
        public static void Postfix(Pawn first, Pawn second, ref bool __result)
        {
            if (__result) return;
            __result = first.relations.DirectRelationExists(DefOfRPR.RPR_Lovefriend, second);
        }
    }

    [HarmonyPatch]
    public static class GeneratedLovePartner_HasAnyLovePartner_Patch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationGenerationChance));
            yield return AccessTools.Method(typeof(PawnRelationWorker_Child), nameof(PawnRelationWorker_Child.CreateRelation));
            yield return AccessTools.Method(typeof(PawnRelationWorker_Sibling), nameof(PawnRelationWorker_Sibling.CreateRelation));
        }
        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var hasAnyLovePartner = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.HasAnyLovePartner));
            var replacement = AccessTools.Method(typeof(GeneratedLovePartner_HasAnyLovePartner_Patch), nameof(HasAnyLovePartnerOrSeeingSomeone));
            int replaced = 0;
            foreach (var code in instructions)
            {
                if (code.Calls(hasAnyLovePartner))
                {
                    code.operand = replacement;
                    replaced++;
                }
                yield return code;
            }
            if (replaced == 0)
                Log.Error($"[Rimpsyche - Relationship] {original.DeclaringType.Name}.{original.Name}: no HasAnyLovePartner call found. Patch had no effect.");
        }
        public static bool HasAnyLovePartnerOrSeeingSomeone(Pawn pawn, bool allowDead)
        {
            var psyche = pawn.compPsyche();
            if (psyche == null) return LovePartnerRelationUtility.HasAnyLovePartner(pawn, allowDead);
            return psyche.LoversCache.Count > 0;
        }
    }
}