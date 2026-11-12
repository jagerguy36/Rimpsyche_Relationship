using HarmonyLib;
using RomanceOnTheRim;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //ROR's Crush quest is off.
    [HarmonyPatch(typeof(QuestNode_Root_Crush), "TestRunInt")]
    public static class QuestNode_Root_Crush_TestRunInt_Patch
    {
        public static bool Prefix(ref bool __result)
        {
            __result = false;
            return false;
        }
    }
}
