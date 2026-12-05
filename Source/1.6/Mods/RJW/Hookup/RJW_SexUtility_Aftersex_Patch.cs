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
            //Aftersex runs once per act (initiator's driver), so both sides are handled here.
            RPR_Utility.ApplyCheating(props.pawn, props.partner);
            RPR_Utility.ApplyCheating(props.partner, props.pawn);
            props.pawn.compPsyche()?.Relationship.Notify_LovinWith(props.partner);
            props.partner.compPsyche()?.Relationship.Notify_LovinWith(props.pawn);
            //Checks both psyches itself.
            if (Rand.Chance(RPR_InteractionUtility.GetBecomeLoveBuddyAfterHookupChance(props.pawn, props.partner)))
                RPR_Utility.MakeLoveBuddies(props.pawn, props.partner);
        }
        private static bool IsSocialHookup(SexProps props) //Check if cheating and relationship promotion should happen
        {
            Pawn a = props.pawn, b = props.partner;
            if (a == null || b == null) return false; // solo
            if (a == b) return false; // solo
            if (props.isRape || props.isWhoring || props.isCoreLovin) return false; // not consensual | core lovin only possible between lovers.
            return a.RaceProps.Humanlike && b.RaceProps.Humanlike; // Only between two humanlikes
        }
    }
}
