using HarmonyLib;
using rjw;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(SexUtility), nameof(SexUtility.Aftersex))]
    public static class RJW_SexUtility_Aftersex_Patch
    {
        public static void Postfix(SexProps props)
        {
            if (!IsSocialHookup(props)) return;
            Log.Message("fell through social hookup check");
            //Aftersex runs once per act (initiator's driver), so both sides are handled here. Partners on another map don't find out.
            RPR_Utility.ApplyCheating(props.pawn, props.partner);
            RPR_Utility.ApplyCheating(props.partner, props.pawn);
            if (!RPR_Utility.CanCreateRomanticRelation(props.pawn, props.partner)) return;
            if (Rand.Value < RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(props.pawn, props.partner))
                RPR_Utility.MakeLoveBuddies(props.pawn, props.partner);
        }
        private static bool IsSocialHookup(SexProps props)
        {
            Pawn a = props.pawn, b = props.partner;
            if (a == null || b == null) return false; // solo
            if (a == b) return false; // solo
            if (props.isRape || props.isWhoring || props.isCoreLovin) return false; // not consensual | cover lovin only possible between lovers.
            if (!a.RaceProps.Humanlike || !b.RaceProps.Humanlike) return false;
            return a.compPsyche()?.Enabled == true && b.compPsyche()?.Enabled == true;
        }
    }
}
