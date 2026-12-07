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
        //private static readonly List<Pawn> tmpCheatedOn = [];
        public static bool Prefix(Pawn cheater, Pawn newPartner)
        {
            if (RPR_Utility.LovePartnerRelationExists(cheater, newPartner)) return false;
            //tmpCheatedOn.Clear();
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
                //tmpCheatedOn.Add(other);
            }
            //if (tmpCheatedOn.Count == 0) return false;
            //if (PawnUtility.ShouldSendNotificationAbout(cheater) || PawnUtility.ShouldSendNotificationAbout(newPartner))
            //{
            //    List<string> partnerNames = new List<string>();
            //    for (int i = 0; i < tmpCheatedOn.Count; i++) partnerNames.Add(tmpCheatedOn[i].LabelShort);
            //    Messages.Message("RPR_MessageCheated".Translate(cheater.Named("CHEATER"), newPartner.Named("NEWPARTNER"), partnerNames.ToCommaList(useAnd: true).Named("PARTNERS")),
            //        new LookTargets(cheater, newPartner), MessageTypeDefOf.NegativeEvent);
            //}
            //tmpCheatedOn.Clear();
            return false;
        }
    }
}
