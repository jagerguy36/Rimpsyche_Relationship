using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch]
    public static class Hospitality_TryInteractRandomly_Patch
    {
        public static bool Prepare() => Rimpsyche_Utility.IsModActive("Orion.Hospitality");
        static MethodBase TargetMethod() => AccessTools.Method("Hospitality.Patches.Pawn_InteractionsTracker_Patch+TryInteractRandomly:Replacement");
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var shuffle = AccessTools.Method(typeof(GenList), nameof(GenList.Shuffle)).MakeGenericMethod(typeof(Pawn));
            int pawnArg = Array.FindIndex(original.GetParameters(), p => p.Name == "___pawn");
            bool patched = false;
            foreach (var code in instructions)
            {
                if (!patched && pawnArg != -1 && code.Calls(shuffle))
                {
                    yield return CodeInstruction.LoadArgument(pawnArg).MoveLabelsFrom(code);
                    yield return CodeInstruction.Call(typeof(Pawn_InteractionsTracker_TryInteractRandomly_Patch), nameof(Pawn_InteractionsTracker_TryInteractRandomly_Patch.ShuffleSeekingRomance));
                    patched = true;
                    continue;
                }
                yield return code;
            }
            if (!patched) Log.Error("[Rimpsyche - Relationship] Hospitality TryInteractRandomly: no Shuffle or ___pawn found. Patch had no effect.");
        }
    }
}
