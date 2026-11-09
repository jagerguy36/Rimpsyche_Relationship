using HarmonyLib;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            Log.Message("[Rimpsyche - Relationship] Patching Romance on the Rim");
            Harmony harmony = new Harmony("rimworld.mod.Maux.RimPsyche.Relationship.RPR_ROR");
            harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
        }
    }
}
