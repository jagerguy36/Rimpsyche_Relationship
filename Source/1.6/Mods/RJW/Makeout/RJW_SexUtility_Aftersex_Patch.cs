using HarmonyLib;
using rjw;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(SexUtility), nameof(SexUtility.Aftersex))]
    public static class RJW_SexUtility_Aftersex_Patch
    {
        public static void Postfix(SexProps props)
        {
            if(props.pawn?.lord.LordJob is RPR_InteractionLord makeoutLord)
            {
                makeoutLord.Notify_ExternalJobFinished();
            }
        }
    }
}
