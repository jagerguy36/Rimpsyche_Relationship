using HarmonyLib;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class PawnRenderer_GetDrawParms
    {
        [HarmonyPatch(typeof(PawnRenderer), "GetDrawParms")]
        public class Patch_GetDrawParms
        {
            public static void Postfix(PawnRenderer __instance, ref PawnDrawParms __result)
            {
                var lord = __instance.pawn.lord?.LordJob as RPR_InteractionLord;
                if (lord?.drawNude == true)
                {
                    __result.flags &= ~PawnRenderFlags.Headgear;
                    __result.flags &= ~PawnRenderFlags.Clothes;
                }
            }
        }
    }
}
