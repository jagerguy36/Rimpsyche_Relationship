using HarmonyLib;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        static HarmonyPatches()
        {
            var harmony = new Harmony("rimworld.mod.Maux.RimPsyche.Relationship");
            harmony.PatchAllUncategorized(Assembly.GetExecutingAssembly());
            if (RimpsycheRelationshipSettings.RPR_RomanceJoinSooner)
            {
                harmony.PatchCategory(Assembly.GetExecutingAssembly(), "RPR_RomanceJoinSooner");
            }
            //if (!Rimpsyche.SexualityModuleLoaded)
            //{
            //    harmony.PatchCategory("RPS_No_RPS");
            //}
        }
    }
}
