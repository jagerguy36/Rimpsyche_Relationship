using HarmonyLib;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [StaticConstructorOnStartup]
    public static class HarmonyInit
    {
        static HarmonyInit()
        {
            Log.Message("[Rimpsyche - Relationship] Patching RJW");
            Harmony harmony = new Harmony("rimworld.mod.Maux.RimPsyche.Relationship.RJW");
            harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
        }
    }
}
