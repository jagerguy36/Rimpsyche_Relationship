using BetterRomance;
using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.RPR_WBR
{
    //WBR's rule for sex outside the relationship.
    [HarmonyPatch(typeof(RPR_Utility), nameof(RPR_Utility.ApplyCheating))]
    public static class RPR_Utility_ApplyCheating_Patch
    {
        public static bool Prefix(Pawn cheater, Pawn newPartner)
        {
            if (RPR_Utility.LovePartnerRelationExists(cheater, newPartner)) return false;
            HistoryEventDef onePartnerMore = cheater.GetHistoryEventForLoveRelationCountPlusOne();
            List<DirectPawnRelation> directRelations = cheater.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                Pawn other = directRelations[i].otherPawn;
                if (other == newPartner || other.Destroyed || other.Dead) continue;
                if (!RelationshipDatabase.CommittedRelationsHash.Contains(directRelations[i].def)) continue;
                if (onePartnerMore.WillingToDoGendered(other.Ideo, cheater.gender) || !other.CaresAboutCheating()) continue;
                if (other.MapHeld != cheater.MapHeld && !Rand.Chance(0.25f)) continue; // WBR: partners elsewhere find out a quarter of the time.
                var memories = other.needs?.mood?.thoughts.memories;
                if (memories == null) continue;
                memories.TryGainMemory(ThoughtDefOf.CheatedOnMe, cheater);
            }
            return false;
        }
    }
}
