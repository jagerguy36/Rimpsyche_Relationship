using HarmonyLib;
using RimWorld;
using rjw;
using rjw.Modules.Attraction;
using rjw.Modules.Attraction.StandardPreferences;
using System.Collections.Generic;
using System.Reflection.Emit;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    //Sexuality module transpiler multiplier on the result of the LerpDouble so this lerp internal transpiler should is fine
    [HarmonyPatch(typeof(R_Relationship), "WhenNotInRelationship")]
    public static class R_Relationship_WhenNotInRelationship_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            int replaced = 0;
            foreach (var code in instructions)
            {
                if (code.opcode == OpCodes.Ldc_R4 && (float)code.operand == 0.25f)
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code); // ref AttractionRequest request
                    yield return CodeInstruction.Call(typeof(R_Relationship_WhenNotInRelationship_Patch), nameof(CheatFactor));
                    replaced++;
                    continue;
                }
                yield return code;
            }
            if (replaced == 0)
                Log.Error("[Rimpsyche - Relationship] RJW R_Relationship.WhenNotInRelationship: no cheat factor constant found. Patch had no effect.");
        }
        public static float CheatFactor(ref AttractionRequest request)
        {
            var pawn = request.Pawn;
            if (pawn.compPsyche()?.Enabled != true) return 0.25f;
            Pawn partner = LovePartnerRelationUtility.ExistingMostLikedLovePartner(pawn, allowDead: false);
            if (partner == null) return 0.25f;
            return 0.5f * Mathf.InverseLerp(50f, -50f, pawn.relations.OpinionOf(partner)); // 0.25 at 0 opinion.
        }
    }

    // Runs before Sexuality's postfix.
    [HarmonyPatch(typeof(R_Homewrecking), "WhenHomewrecking")]
    public static class R_Homewrecking_WhenHomewrecking_Patch
    {
        [HarmonyBefore("rimworld.mod.Maux.RimPsyche.Sexuality.RJW")]
        public static void Postfix(ref float __result, ref AttractionRequest request)
        {
            if (__result >= 0.75f) return;
            if (!RPR_Utility.AnyRomanticRelationExists(request.Pawn, request.Target)) return;
            __result = 0.75f;
        }
    }

    // RJW asks "would a partner get mad?" through the partners' ideo
    // Vanilla RW and Rel Module both does it based on the pawn's ideo (ApplyCheating checks if the pawn has a free slot)
    // Only used by CanFoolAround and R_Homewrecking
    // Returns true when someone would be mad: the pawn has no free slot, and a committed partner who isn't Free Approved
    [HarmonyPatch(typeof(xxx), nameof(xxx.HasNonPolyPartner))]
    public static class RJW_xxx_HasNonPolyPartner_Patch
    {
        public static bool Prefix(Pawn pawn, ref bool __result)
        {
            __result = false;
            if (pawn.relations == null) return false;
            if (RPR_Utility.HasAvailablePartnerSlot(pawn)) return false;
            bool anyoneWouldMind = false;
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (!RelationshipDatabase.CommittedRelationsHash.Contains(directRelations[i].def)) continue;
                Pawn other = directRelations[i].otherPawn;
                if (other.Destroyed || other.Dead) continue;
                if (ModsConfig.IdeologyActive && other.Ideo?.HasPrecept(DefOfRPR.Lovin_FreeApproved) == true) continue;
                if (RJWHookupSettings.CheatIfSafe && (other.Suspended || other.MapHeld != pawn.MapHeld)) continue;
                anyoneWouldMind = true;
                break;
            }
            __result = anyoneWouldMind;
            return false;
        }
    }

    // Neutralize SharedBedMeansPoly to false;
    [HarmonyPatch(typeof(AttractionUtility), nameof(AttractionUtility.CanFoolAround), [typeof(Pawn), typeof(bool)])]
    public static class RJW_AttractionUtility_CanFoolAround_SharedBed_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var sharedBedMeansPoly = AccessTools.Field(typeof(RJWHookupSettings), nameof(RJWHookupSettings.SharedBedMeansPoly));
            bool patched = false;
            foreach (var code in instructions)
            {
                if (!patched && code.LoadsField(sharedBedMeansPoly))
                {
                    yield return new CodeInstruction(OpCodes.Ldc_I4_0).MoveLabelsFrom(code);
                    patched = true;
                    continue;
                }
                yield return code;
            }
            if (!patched)
                Log.Error("[Rimpsyche - Relationship] RJW AttractionUtility.CanFoolAround: no SharedBedMeansPoly load found. Patch had no effect.");
        }
    }
}
