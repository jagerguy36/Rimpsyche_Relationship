using HarmonyLib;
using RimWorld;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            Log.Message("[Rimpsyche - Relationship] Patching Way Better Romance");
            Harmony harmony = new Harmony("rimworld.mod.Maux.RimPsyche.Relationship.RPR_WBR");
            harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
            DefDatabase<ThoughtDef>.GetNamed("Affair").stages[1].baseOpinionOffset = -20f; // Seeing someone else -25 -> -20
        }
    }
}
