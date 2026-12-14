using HarmonyLib;
using LoveyDoveySexWithEuterpe;
using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_Intimacy
{
    //With integrated selection, ordered seduction follows the autonomous rule: consummated partners only (same filter as GetAllLovinCandidatesForPawn).
    [HarmonyPatch(typeof(FloatMenuOptionProvider_TryToSeduce), "GetSingleOptionFor")]
    public static class FloatMenuOptionProvider_TryToSeduce_GetSingleOptionFor_Patch
    {
        public static bool Prefix(ref FloatMenuOption __result, Pawn partner, FloatMenuContext context)
        {
            if (!RimpsycheRelationshipSettings.RPR_Intimacy_IntegrateSelection) return true;
            Pawn initiator = context.FirstSelectedPawn;
            if (initiator == null || partner == null || initiator == partner) return true;
            if (!RPR_Utility.IsOurRelationFlow(initiator, partner)) return true;
            //IsOurRelationFlow means at least one has psyche
            bool hasRelation = initiator.compPsyche() is { } initPsyche
                ? initPsyche.TryGetRomanticRelationDef(partner, out PawnRelationDef relDef)
                : partner.compPsyche().TryGetRomanticRelationDef(initiator, out relDef);
            if (hasRelation && RelationshipDatabase.ConsummatedRelationsHash.Contains(relDef)) return true;
            __result = new FloatMenuOption("SEX_CannotSeduce".Translate(partner.LabelShort) + "RPR_Intimacy_SeduceNotPartners".Translate(), null, MenuOptionPriority.DisabledOption);
            return false;
        }
    }
}
