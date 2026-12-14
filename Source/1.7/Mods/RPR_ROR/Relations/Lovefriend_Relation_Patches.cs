using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //Lovefriend starts ROR's courtship (heart in the opinion) and refreshes ROR's lover cache (ROR's  Lover mechanism)
    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.AddDirectRelation))]
    public static class Pawn_RelationsTracker_AddDirectRelation_Lovefriend_Patch
    {
        public static void Postfix(PawnRelationDef def, Pawn ___pawn, Pawn otherPawn)
        {
            if (def != DefOfRPR.RPR_Lovefriend) return;
            if (PawnGenerator.IsBeingGenerated(___pawn)) return;
            HarmonyPatch_NotifyRelationshipChanged.RecordCourtship(___pawn, otherPawn);
        }
    }

    //ROR refreshes its lover cache only when Lover/Fiance/Spouse is removed.
    [HarmonyPatch(typeof(Pawn_RelationsTracker), nameof(Pawn_RelationsTracker.TryRemoveDirectRelation))]
    public static class Pawn_RelationsTracker_TryRemoveDirectRelation_Lovefriend_Patch
    {
        public static void Postfix(bool __result, PawnRelationDef def, Pawn ___pawn, Pawn otherPawn)
        {
            if (!__result || def != DefOfRPR.RPR_Lovefriend) return;
            HarmonyPatch_NotifyRelationshipChanged.Notify_CachedLoversDirty(___pawn, otherPawn);
        }
    }

    //Prevent Lover relation overwrite courtship.
    //Skips only while the record is still at the courtship stage and the pair hasn't broken up since.
    [HarmonyPatch(typeof(Need_Romance), nameof(Need_Romance.RecordCourtshipWith))]
    public static class Need_Romance_RecordCourtshipWith_Patch
    {
        public static bool Prefix(Need_Romance __instance, Pawn recipient, bool breakup)
        {
            if (breakup) return true;
            if (!__instance.RelationRecords.TryGetValue(recipient, out RelationRecord record)) return true;
            if (record.courtshipTick == -1 || record.engagementTick != -1 || record.marriageTick != -1) return true;
            return record.breakupTick >= record.courtshipTick;
        }
    }

    //Existing saves.
    [HarmonyPatch(typeof(Need_Romance), "TryRecoverStartTickOfCurrentRelation")]
    public static class Need_Romance_TryRecoverStartTickOfCurrentRelation_Patch
    {
        public static void Postfix(Need_Romance __instance, Pawn ___pawn)
        {
            List<DirectPawnRelation> relations = ___pawn.relations?.DirectRelations;
            if (relations == null) return;
            for (int i = 0; i < relations.Count; i++)
            {
                DirectPawnRelation rel = relations[i];
                if (rel.def != DefOfRPR.RPR_Lovefriend) continue;
                if (__instance.RelationRecords.ContainsKey(rel.otherPawn)) continue;
                __instance.RecordCourtshipWith(rel.otherPawn, rel.startTicks);
            }
        }
    }
}
