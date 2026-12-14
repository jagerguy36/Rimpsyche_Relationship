using HarmonyLib;
using RimWorld;
using LoveyDoveySexWithEuterpe;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    //A rejected steamy flirts
    [HarmonyPatch(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.ResolveFailure))]
    public static class RPR_FlirtUtility_ResolveFailure_Patch
    {
        public static void Postfix(Pawn init, Pawn reci, InteractionDef logDef)
        {
            if (logDef == DefOfRPR.RPR_RomanticInteraction_SteamyFlirt) SexUtilities.AddSeductionRejection(init, reci);
        }
    }

    [HarmonyPatch(typeof(RPR_FlirtUtility), nameof(RPR_FlirtUtility.ResolveFizzle))]
    public static class RPR_FlirtUtility_ResolveFizzle_Patch
    {
        public static void Postfix(Pawn init, Pawn reci, InteractionDef logDef)
        {
            if (logDef == DefOfRPR.RPR_RomanticInteraction_SteamyFlirt) SexUtilities.AddSeductionRejection(init, reci);
        }
    }
}
