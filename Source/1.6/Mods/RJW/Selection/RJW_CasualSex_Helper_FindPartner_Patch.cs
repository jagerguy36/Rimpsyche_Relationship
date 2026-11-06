using HarmonyLib;
using rjw;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RJW
{
    [HarmonyPatch(typeof(CasualSex_Helper), nameof(CasualSex_Helper.PotentialPartnersFor))]
    public static class RJW_CasualSex_Helper_FindPartner_Patch
    {
        static IEnumerable<Pawn> Postfix(IEnumerable<Pawn> result, Pawn pawn)
        {
            if (!RimpsycheRelationshipSettings.RPR_RJW_IntegrateSelection || pawn.compPsyche() is not { } pawnPsyche)
            {
                foreach (var p in result)  yield return p;
                yield break;
            }
            foreach (var p in result)
            {
                if (!RPR_Utility.IsOurRelationFlow(pawn, p) || (pawnPsyche.LoversCache.TryGetValue(p.thingIDNumber, out var relDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)))
                {
                    yield return p;
                }
            }
        }
    }
}
