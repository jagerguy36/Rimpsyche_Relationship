using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    //IntimacyGiver_Sex -> FindLovinPartner for autonomous partenr seeking
    //Candidates are FreeColonistsSpawned and the giver runs for colonists only.
    [HarmonyPatch(typeof(SexUtilities), nameof(SexUtilities.GetAllLovinCandidatesForPawn))]
    public static class Intimacy_SexUtilities_GetAllLovinCandidatesForPawn_Patch
    {
        public static void Postfix(ref List<Pawn> __result, Pawn asker) 
        {
            if (!RimpsycheRelationshipSettings.RPR_Intimacy_IntegrateSelection) return;
            var askerPsyche = asker.compPsyche();
            bool askerHasPsyche = askerPsyche != null;
            var filtered = new List<Pawn>(__result.Count);
            foreach (var candidate in __result)
            {
                if (!RPR_Utility.IsOurRelationFlow(asker, candidate))
                {
                    filtered.Add(candidate);
                    continue;
                }
                if (askerHasPsyche)
                {
                    if (askerPsyche.TryGetRomanticRelationDef(candidate, out var relDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)) filtered.Add(candidate);
                }
                else
                {
                    //IsOurRelationFlow checked enabled psyche.
                    if (candidate.compPsyche().TryGetRomanticRelationDef(asker, out var relDef) && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)) filtered.Add(candidate);
                }
            }
            __result = filtered;
        }
    }
}
