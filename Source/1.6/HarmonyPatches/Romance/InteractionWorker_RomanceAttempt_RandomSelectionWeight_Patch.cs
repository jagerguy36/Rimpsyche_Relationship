// using HarmonyLib;
// using RimWorld;
// using Verse;
// using UnityEngine;

// namespace Maux36.RimPsyche.Relationship
// {
//     //Opinion Factor is used to Calculate Success Chance. Maintain baseline opinion factor for random selection chance (lerps 5~100)
//     //This makes success chance bigger, because other factors will interact with it.
//     [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "OpinionFactor")]
//     public static class InteractionWorker_RomanceAttempt_OpinionFactor_Patch
//     {
//         public static bool Prefix(Pawn initiator, Pawn recipient, ref float __result)
//         {
//             var compPsyche = initiator.compPsyche();
//             if (compPsyche?.Enabled == true)
//             {
//                 __result = Mathf.InverseLerp(5f, 45f, recipient.relations.OpinionOf(initiator));
//                 return false;
//             }
//             // Original:
//             // return Mathf.InverseLerp(5f, 100f, recipient.relations.OpinionOf(initiator));
//             return true;
//         }
//     }
// }

//Leave the original opinion factors alone, as other mods might use it.