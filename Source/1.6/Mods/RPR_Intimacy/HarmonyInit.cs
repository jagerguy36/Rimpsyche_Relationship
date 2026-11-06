using HarmonyLib;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            Log.Message("[Rimpsyche - Relationship] Patching Intimacy");
            Harmony harmony = new Harmony("rimworld.mod.Maux.RimPsyche.Relationship.RPR_Intimacy");
            harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
        }
    }
}
