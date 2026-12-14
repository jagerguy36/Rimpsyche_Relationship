using HarmonyLib;
using rjw;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(RPR_Utility), nameof(RPR_Utility.IsCarryingChildOf))]
    public static class RJW_RPR_Utility_IsCarryingChildOf_Patch
    {
        public static bool Prefix(ref bool __result, Pawn carrier, Pawn partner)
        {
            __result = false;
            List<Hediff> hediffs = carrier.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                if (!hediffs[i].def.pregnant) continue;
                if ((hediffs[i] is HediffWithParents pregnancy && (pregnancy.Father == partner || pregnancy.Mother == partner))
                    || (hediffs[i] is Hediff_BasePregnancy rjwPregnancy && rjwPregnancy.is_discovered && rjwPregnancy.father == partner))
                {
                    __result = true;
                    break;
                }
            }
            return false;
        }
    }
}
