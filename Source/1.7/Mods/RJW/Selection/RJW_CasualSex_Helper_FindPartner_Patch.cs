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
            // Nymphos look for anyone.
            if (!RimpsycheRelationshipSettings.RPR_RJW_IntegrateSelection || xxx.is_nympho(pawn))
            {
                foreach (var p in result)  yield return p;
                yield break;
            }
            var pawnPsyche = pawn.compPsyche();
            bool pawnHasPsyche=  pawnPsyche != null;
            foreach (var p in result)
            {
                if (!RPR_Utility.IsOurRelationFlow(pawn, p))
                {
                    yield return p;
                    continue;
                }
                if (pawnHasPsyche)
                {
                    if (pawnPsyche.TryGetRomanticRelationDef(p, out var relDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)) yield return p;
                }
                else
                {
                    //IsOurRelationFlow checked enabled psyche.
                    if (p.compPsyche().TryGetRomanticRelationDef(pawn, out var relDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)) yield return p;
                }
            }
        }
    }
}
