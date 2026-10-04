using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class TryRomancePatch
    {
        [HarmonyPatch(typeof(RelationsUtility), "GiveRomanceJob")]
        public static class Patch_RelationsUtility
        {
            private static readonly FieldInfo from = AccessTools.Field(typeof(InteractionDefOf), nameof(InteractionDefOf.RomanceAttempt));
            private static readonly FieldInfo to = AccessTools.Field(typeof(DefOfRPR), nameof(DefOfRPR.RPR_RomanticInteraction_StartFlirt));

            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var codes = new List<CodeInstruction>(instructions);
                int swapped = 0;
                for (int i = 0; i < codes.Count; i++)
                {
                    if (codes[i].LoadsField(from))
                    {
                        codes[i].operand = to;
                        swapped++;
                    }
                    yield return codes[i];

                }
                if (swapped == 0)
                    Log.Error("[Rimpsyche - Relationship] RelationsUtility.GiveRomanceJob: no call to RomanceAttempt found. Patch had no effect.");
            }
        }
    }
}
