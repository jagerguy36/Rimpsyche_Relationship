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
            bool pawnColonist = pawn.IsColonist;
            bool pawnPrisoner = pawn.IsPrisoner;
            foreach (var p in result)
            {
                bool ourFlow;
                if (pawnPrisoner && p.IsPrisoner) ourFlow = RimpsycheRelationshipSettings.RPR_AllowRelationPrisonerPrisoner;
                else if ((pawnColonist && p.IsPrisoner) || (pawnPrisoner && p.IsColonist)) ourFlow = RimpsycheRelationshipSettings.RPR_AllowRelationColonistPrisoner;
                else ourFlow = pawnColonist || p.IsColonist;

                if (!ourFlow || (pawnPsyche.LoversCache.TryGetValue(p.thingIDNumber, out var relDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)))
                {
                    yield return p;
                }
            }
        }
    }
}
