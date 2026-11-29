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
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RomanceOnTheRim_GetJoyTogether.shortHash);
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RomanceOnTheRim_SkygazeTogether.shortHash);
            if (CustomThoughtDefOf.RomanceOnTheRim_MusicalPerformance != null) //Royalty only
                RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RomanceOnTheRim_MusicalPerformance.shortHash);
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RotR_Memory_SharedReading.shortHash);
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RotR_Memory_ReadTogether.shortHash);
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RotR_Memory_SnowballFight.shortHash);
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RotR_Memory_StrollTogether.shortHash);
            RimpsycheDatabase.DateThoughtHash.Add(CustomThoughtDefOf.RotR_Memory_SwimTogether.shortHash);
        }
    }
}
