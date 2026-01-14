using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;

namespace Maux36.RimPsyche.Relationship
{
    //Opinion Factor is used to Calculate Success Chance
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "OpinionFactor")]
    public static class InteractionWorker_RomanceAttempt_OpinionFactor_Patch
    {
        public static bool Prefix(Pawn initiator, Pawn recipient, ref float __result)
        {
            var compPsyche = initiator.compPsyche();
            if (compPsyche?.Enabled == true)
            {
                __result = Mathf.InverseLerp(5f, 45f, recipient.relations.OpinionOf(initiator));
                return false;
            }
            return true;
        }
    }
}

//Maintain baseline opinion factor for random selection chance (lerps 5~100)
//Setting the highest opinion point for selection weight to some point too low will encourage pawns who does not know each other that will to attempt romance
//This wil have negative impact on SweetScore, which will skew the general attempts towards steamy.

//On success chance, modify Opinion factor to lerp 5~45, significantly lowering the highest ceiling.
//This allows the opinion above 45 to have factor of 1, essentially bringing the chance of success to other factors as long as the opinion is higher than 45.

// using HarmonyLib;
// using RimWorld;
// using System.Collections.Generic;
// using System.Reflection;
// using System.Reflection.Emit;
// using UnityEngine;

// namespace Maux36.RimPsyche.Relationship
// {
//     [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.RandomSelectionWeight))]
//     public static class InteractionWorker_RomanceAttempt_RandomSelectionWeight_Patch
//     {
//         static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
//         {
//             var codes = new List<CodeInstruction>(instructions);
//             var inverseLerpMethod = AccessTools.Method(typeof(Mathf), nameof(Mathf.InverseLerp));
//             //LovePartnerRelationExists checks for committed partners, i.e. LoveFriends(needs to add using harmony), Lovers, Fiances, Spouses
//             var LovePartnerRelationExistsMethod = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists));

//             for (int i = 0; i < codes.Count; i++)
//             {
//                 var code = codes[i];
//                 //Remove LovePartnerRelationExists check between initiator and recipient.
//                 //This is done so that romantic interaction between lovers can also use Romance attempt as their base
//                 //This may be removed if the romantic interactions between lovers end up not using Romance attempt as the base.
//                 if (i + 5 < codes.Count &&
//                     codes[i].opcode == OpCodes.Ldarg_1 &&
//                     codes[i + 1].opcode == OpCodes.Ldarg_2 &&
//                     codes[i + 2].opcode == OpCodes.Call && (MethodInfo)codes[i + 2].operand == LovePartnerRelationExistsMethod &&
//                     codes[i + 5].opcode == OpCodes.Ret)
//                 {
//                     if (code.labels != null && code.labels.Count > 0)
//                     {
//                         codes[i + 6].labels.AddRange(code.labels);
//                     }
//                     i += 5;
//                     continue;
//                 }


//                 //Remove * num7 (opinion lerp) so that each interaction can define their own lerp.
//                 if (i + 4 < codes.Count &&
//                     codes[i + 1].opcode == OpCodes.Ldc_R4 && (float)codes[i + 1].operand == 100f &&
//                     codes[i + 4].opcode == OpCodes.Call && (MethodInfo)codes[i + 4].operand == inverseLerpMethod)
//                 {
//                     yield return new CodeInstruction(OpCodes.Ldc_R4, 1f);
//                     i += 4;
//                     continue;
//                 }

//                 yield return code;
//             }
//         }
//     }
// }


//Removing existing lovers check is useless because still the interaction checks for additional lover slot.

//Should patch success chance and remove opinionfactor, so that it can be defined based on the relationship and the kind of interaction pawns are trying to do.