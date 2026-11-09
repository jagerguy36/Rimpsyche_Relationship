using HarmonyLib;
using RomanceOnTheRim;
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

            //ROR activity memories
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RomanceOnTheRim_GetJoyTogether);
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RomanceOnTheRim_SkygazeTogether);
            if (CustomThoughtDefOf.RomanceOnTheRim_MusicalPerformance != null) //Royalty only
                RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RomanceOnTheRim_MusicalPerformance);
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RotR_Memory_SharedReading);
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RotR_Memory_ReadTogether);
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RotR_Memory_SnowballFight);
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RotR_Memory_StrollTogether);
            RimpsycheDatabase.DateThoughtDefs.Add(CustomThoughtDefOf.RotR_Memory_SwimTogether);
        }
    }
}
