using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(Pawn_InteractionsTracker), "TryInteractRandomly")]
    public static class Pawn_InteractionsTracker_TryInteractRandomly_Patch
    {
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var shuffle = AccessTools.Method(typeof(GenList), nameof(GenList.Shuffle)).MakeGenericMethod(typeof(Pawn));
            var pawnField = AccessTools.Field(typeof(Pawn_InteractionsTracker), "pawn");
            bool patched = false;
            foreach (var code in instructions)
            {
                if (!patched && code.Calls(shuffle))
                {
                    yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code);
                    yield return new CodeInstruction(OpCodes.Ldfld, pawnField);
                    yield return CodeInstruction.Call(typeof(Pawn_InteractionsTracker_TryInteractRandomly_Patch), nameof(ShuffleSeekingRomance));
                    patched = true;
                    continue;
                }
                yield return code;
            }
            if (!patched) Log.Error("[Rimpsyche - Relationship] Pawn_InteractionsTracker.TryInteractRandomly: no Shuffle found. Patch had no effect.");
        }

        private const float SeekChance = 0.3f;
        private static readonly List<int> tmpTargetIds = [];
        internal static void ShuffleSeekingRomance(List<Pawn> list, Pawn pawn)
        {
            var psyche = pawn.compPsyche();
            if (psyche?.Enabled != true || !Rand.Chance(SeekChance))
            {
                list.Shuffle();
                return;
            }
            tmpTargetIds.Clear();
            int crushId = RPR_FlirtUtility.GetCrushPawnIdNumber(pawn, psyche);
            if (crushId != -1) tmpTargetIds.Add(crushId);
            if (psyche.ShouldTick) //holds a casual relation
            {
                foreach (var kv in psyche.LoversCache)
                {
                    if (RimpsycheDatabase.RelationCullTick.ContainsKey(kv.Value)) tmpTargetIds.Add(kv.Key); //casual relations only
                }
            }
            if (tmpTargetIds.Count == 0)
            {
                list.Shuffle();
                return;
            }
            //GenList.Shuffle with swap at the end.
            int seat = -1;
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = Rand.RangeInclusive(0, n);
                Pawn settled = list[k];
                list[k] = list[n];
                list[n] = settled;
                if (seat == -1 && tmpTargetIds.Contains(settled.thingIDNumber)) seat = n;
            }
            if (seat > 0)
            {
                Pawn target = list[seat];
                list[seat] = list[0];
                list[0] = target;
            }
        }
    }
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
