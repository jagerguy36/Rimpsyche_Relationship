using HarmonyLib;
using RimWorld;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch]
    public static class RJW_RMB_Socialize_Socialize_Patch
    {
        static MethodBase TargetMethod() => AccessTools.Method("rjw.RMB_Socialize:Socialize");
        public static bool Prefix(Pawn pawn, ref InteractionDef interaction)
        {
            if (interaction != InteractionDefOf.RomanceAttempt) return true;
            if (pawn.relations.IsTryRomanceOnCooldown)
            {
                int numTicks = pawn.relations.romanceEnableTick - Find.TickManager.TicksGame;
                Messages.Message("RPR_RJW_RomanceOnCooldown".Translate(pawn, numTicks.ToStringTicksToPeriod()), MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }
            pawn.relations.romanceEnableTick = Find.TickManager.TicksGame + RPR_InteractionWorker_Flirt.TryRomanceCooldownTicks;
            interaction = DefOfRPR.RPR_RomanticInteraction_StartFlirt;
            return true;
        }
    }
}
