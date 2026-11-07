using HarmonyLib;
using RimWorld;
using System.Reflection;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch]
    public static class RJW_RMB_Socialize_Socialize_Patch
    {
        static MethodBase TargetMethod() => AccessTools.Method("rjw.RMB_Socialize:Socialize");
        public static void Prefix(ref InteractionDef interaction)
        {
            if (interaction == InteractionDefOf.RomanceAttempt) interaction = DefOfRPR.RPR_RomanticInteraction_StartFlirt;
        }
    }
}
