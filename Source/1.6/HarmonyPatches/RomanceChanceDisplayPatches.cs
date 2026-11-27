using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    // 1. Float menu label and the social tab romance list.
    [HarmonyPatch(typeof(RelationsUtility), nameof(RelationsUtility.RomanceOption))]
    public static class Patch_RelationsUtility_RomanceOption
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.SuccessChance));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.OrderedFlirtChance));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];

            }
            if (swapped == 0)
                Log.Error($"[Rimpsyche - Relationship] RelationsUtility.RomanceOption: no call to SuccessChance found. Patch had no effect.");
        }
    }
    // 2. Social tab row tooltip. Use Cache
    [HarmonyPatch(typeof(SocialCardUtility), "RomanceExplanation")]
    public static class Patch_SocialCardUtility_RomanceExplanation
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(InteractionWorker_RomanceAttempt), nameof(InteractionWorker_RomanceAttempt.SuccessChance));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(Patch_SocialCardUtility_RomanceExplanation), nameof(TooltipFlirtChance));
        internal static int cachedRomancerId = -1;
        internal static int cachedTargetId = -1;
        internal static int cachedTick;
        internal static float cachedChance;

        public static float TooltipFlirtChance(Pawn initiator, Pawn recipient, float baseChance)
        {
            int tick = Find.TickManager.TicksGame;
            if (initiator.thingIDNumber != cachedRomancerId || recipient.thingIDNumber != cachedTargetId || tick - cachedTick >= Patch_SocialCardUtility_RomanceOptions.RecacheTicks)
            {
                cachedChance = RPR_FlirtUtility.OrderedFlirtChance(initiator, recipient, baseChance);
                cachedRomancerId = initiator.thingIDNumber;
                cachedTargetId = recipient.thingIDNumber;
                cachedTick = tick;
            }
            return cachedChance;
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];

            }
            if (swapped == 0)
                Log.Error($"[Rimpsyche - Relationship] SocialCardUtility.RomanceExplanation: no call to SuccessChance found. Patch had no effect.");
        }
    }
    // 3. Try Romance button hovered check.
    [HarmonyPatch(typeof(SocialCardUtility), "DrawTryRomance")]
    public static class Patch_SocialCardUtility_DrawTryRomance
    {
        public static bool hovered;
        public static void Prefix(Rect buttonRect)
        {
            hovered = Mouse.IsOver(buttonRect);
        }
    }
    // 4. Use Cache to return RomanceOptions.
    [HarmonyPatch(typeof(SocialCardUtility), "RomanceOptions")]
    public static class Patch_SocialCardUtility_RomanceOptions
    {
        internal const int RecacheTicks = 60;
        internal static int cachedRomancerId = -1;
        internal static int cachedTick;
        internal static List<FloatMenuOption> cachedList;

        public static bool Prefix(Pawn romancer, ref List<FloatMenuOption> __result, out bool __state)
        {
            __state = cachedList == null
                || romancer.thingIDNumber != cachedRomancerId
                || (Patch_SocialCardUtility_DrawTryRomance.hovered && Find.TickManager.TicksGame - cachedTick >= RecacheTicks);
            if (__state) return true;
            __result = cachedList;
            return false;
        }
        public static void Postfix(Pawn romancer, List<FloatMenuOption> __result, bool __state)
        {
            if (!__state) return;
            cachedList = __result;
            cachedRomancerId = romancer.thingIDNumber;
            cachedTick = Find.TickManager.TicksGame;
        }
    }
    // 5. Cache Clear
    [HarmonyPatch(typeof(SocialCardUtility), nameof(SocialCardUtility.ClearCaches))]
    public static class Patch_SocialCardUtility_ClearCaches
    {
        public static void Postfix()
        {
            Patch_SocialCardUtility_RomanceOptions.cachedList = null;
            Patch_SocialCardUtility_RomanceOptions.cachedRomancerId = -1;
            Patch_SocialCardUtility_RomanceExplanation.cachedRomancerId = -1;
        }
    }
}
