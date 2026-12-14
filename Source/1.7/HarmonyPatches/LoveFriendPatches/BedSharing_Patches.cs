using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class LoveFriendUtility
    {
        public static bool IsBedSharePartnerRelation(PawnRelationDef relation)
        {
            if (relation != PawnRelationDefOf.Lover && relation != PawnRelationDefOf.Fiance)
            {
                return relation == PawnRelationDefOf.Spouse;
            }
            return true;
        }
        public static bool ShareBedPartnerRelationExists(Pawn first, Pawn second)
        {
            if (!first.relations.DirectRelationExists(PawnRelationDefOf.Lover, second) && !first.relations.DirectRelationExists(PawnRelationDefOf.Fiance, second))
            {
                return first.relations.DirectRelationExists(PawnRelationDefOf.Spouse, second);
            }
            return true;
        }
        private static readonly List<DirectPawnRelation> tmpExistingSharedBedPartners = new();
        public static List<DirectPawnRelation> ExistingShareBedPartners(Pawn pawn, bool allowDead = true)
        {
            tmpExistingSharedBedPartners.Clear();
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (IsBedSharePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed || allowDead))
                {
                    tmpExistingSharedBedPartners.Add(directRelations[i]);
                }
            }
            return tmpExistingSharedBedPartners;
        }
        public static int ExistingShareBedPartnersCount(Pawn pawn, bool allowDead = true)
        {
            int num = 0;
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (IsBedSharePartnerRelation(directRelations[i].def) && (!directRelations[i].otherPawn.Destroyed || allowDead))
                {
                    num++;
                }
            }
            return num;
        }
        public static DirectPawnRelation ExistingMostLikedShareBedPartnerRel(Pawn p, bool allowDead)
        {
            if (!p.RaceProps.IsFlesh)
            {
                return null;
            }
            DirectPawnRelation directPawnRelation = null;
            int num = int.MinValue;
            List<DirectPawnRelation> directRelations = p.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if ((allowDead || !directRelations[i].otherPawn.Dead) && IsBedSharePartnerRelation(directRelations[i].def))
                {
                    int num2 = p.relations.OpinionOf(directRelations[i].otherPawn);
                    if (directPawnRelation == null || num2 > num)
                    {
                        directPawnRelation = directRelations[i];
                        num = num2;
                    }
                }
            }
            return directPawnRelation;
        }
        private static readonly List<DirectPawnRelation> tmpShareBedRelations = new();
        public static List<DirectPawnRelation> GetShareBedRelations(Pawn pawn, bool includeDead, bool orderByCommitmentLevel)
        {
            tmpShareBedRelations.Clear();
            List<DirectPawnRelation> directRelations = pawn.relations.DirectRelations;
            for (int i = 0; i < directRelations.Count; i++)
            {
                if (IsBedSharePartnerRelation(directRelations[i].def) && (includeDead || !directRelations[i].otherPawn.Dead))
                {
                    tmpShareBedRelations.Add(directRelations[i]);
                }
            }
            return tmpShareBedRelations;
        }
    }

    // 1. ThoughtWorker_WantToSleepWithSpouseOrLover
    [HarmonyPatch(typeof(ThoughtWorker_WantToSleepWithSpouseOrLover), "CurrentStateInternal")]
    public static class Patch_WantToSleepWithSpouseOrLover
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.ExistingLovePartners));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ExistingShareBedPartners));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
                    
            }
            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] ThoughtWorker_WantToSleepWithSpouseOrLover: no call to ExistingLovePartners found. Patch had no effect.");
        }
    }

    // 2 + 3. Alert_NeedColonistBeds
    [HarmonyPatch(typeof(Alert_NeedColonistBeds), nameof(Alert_NeedColonistBeds.AvailableColonistBeds))]
    public static class Patch_Alert_NeedColonistBeds
    {
        private static readonly MethodInfo fromPartners = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.ExistingLovePartners));
        private static readonly MethodInfo toPartners = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ExistingShareBedPartners));

        private static readonly MethodInfo fromCount = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.ExistingLovePartnersCount));
        private static readonly MethodInfo toCount = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ExistingShareBedPartnersCount));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swappedPartners = 0;
            int swappedCount = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromPartners))
                {
                    codes[i].operand = toPartners;
                    swappedPartners++;
                }
                else if (codes[i].Calls(fromCount))
                {
                    codes[i].operand = toCount;
                    swappedCount++;
                }
                yield return codes[i];
            }

            if (swappedPartners == 0)
                Log.Error("[Rimpsyche - Relationship] Alert_NeedColonistBeds: no call to ExistingLovePartners found. Patch had no effect.");
            if (swappedCount == 0)
                Log.Error("[Rimpsyche - Relationship] Alert_NeedColonistBeds: no call to ExistingLovePartnersCount found. Patch had no effect.");
        }
    }

    // 4. RestUtility.FindBedFor
    [HarmonyPatch(typeof(RestUtility), nameof(RestUtility.FindBedFor), new[] { typeof(Pawn), typeof(Pawn), typeof(bool), typeof(bool), typeof(GuestStatus?) })]
    public static class Patch_FindBedFor
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.ExistingMostLikedLovePartnerRel));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ExistingMostLikedShareBedPartnerRel));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }

            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] RestUtility.FindBedFor: no call to ExistingMostLikedLovePartnerRel found. Patch had no effect.");
        }
    }

    // 5. LovePartnerRelationUtility.GetMostDislikedNonPartnerBedOwner
    [HarmonyPatch(typeof(LovePartnerRelationUtility), "GetMostDislikedNonPartnerBedOwner")]
    public static class Patch_GetMostDislikedNonPartnerBedOwner
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ShareBedPartnerRelationExists));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }

            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] GetMostDislikedNonPartnerBedOwner: no call to LovePartnerRelationExists found. Patch had no effect.");
        }
    }

    // 6. Pawn.CheckForDisturbedSleep
    [HarmonyPatch(typeof(Pawn), "CheckForDisturbedSleep")]
    public static class Patch_CheckForDisturbedSleep
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ShareBedPartnerRelationExists));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }
            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] Pawn.CheckForDisturbedSleep: no call to LovePartnerRelationExists found. Patch had no effect.");
        }
    }

    // 7. Toils_LayDown.ApplyBedRelatedEffects
    [HarmonyPatch(typeof(Toils_LayDown), "ApplyBedRelatedEffects")]
    public static class Patch_ApplyBedRelatedEffects
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ShareBedPartnerRelationExists));

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }
            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] Toils_LayDown.ApplyBedRelatedEffects: no call to LovePartnerRelationExists found. Patch had no effect.");
        }
    }

    // 8. RestUtility.IsAnyOwnerLovePartnerOf
    [HarmonyPatch(typeof(RestUtility), "IsAnyOwnerLovePartnerOf")]
    public static class Patch_IsAnyOwnerLovePartnerOf
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(LovePartnerRelationUtility), nameof(LovePartnerRelationUtility.LovePartnerRelationExists));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.ShareBedPartnerRelationExists));
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }
            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] RestUtility.IsAnyOwnerLovePartnerOf: no call to LovePartnerRelationExists found. Patch had no effect.");
        }
    }

    // 9. InteractionWorker_RomanceAttempt.GetNewLoversLetter
    [HarmonyPatch(typeof(InteractionWorker_RomanceAttempt), "GetNewLoversLetter")]
    public static class Patch_GetNewLoversLetter
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(BedUtility), nameof(BedUtility.WillingToShareBed));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(Patch_GetNewLoversLetter), nameof(RPR_WillingToShareBed));
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }
            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] InteractionWorker_RomanceAttempt.GetNewLoversLetter: no call to WillingToShareBed found. Patch had no effect.");
        }
        public static bool RPR_WillingToShareBed(Pawn pawn1, Pawn pawn2)
        {
            return BedUtility.WillingToShareBed(pawn1, pawn2) && LoveFriendUtility.ShareBedPartnerRelationExists(pawn1, pawn2);
        }
    }

    // 10. SpouseRelationUtility.GetLoveCluster (bedroom vs barracks, royal private bedroom)
    [HarmonyPatch(typeof(SpouseRelationUtility), nameof(SpouseRelationUtility.GetLoveCluster))]
    public static class Patch_GetLoveCluster
    {
        private static readonly MethodInfo fromM = AccessTools.Method(typeof(SpouseRelationUtility), nameof(SpouseRelationUtility.GetLoveRelations));
        private static readonly MethodInfo toM = AccessTools.Method(typeof(LoveFriendUtility), nameof(LoveFriendUtility.GetShareBedRelations));
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            int swapped = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].Calls(fromM))
                {
                    codes[i].operand = toM;
                    swapped++;
                }
                yield return codes[i];
            }
            if (swapped == 0)
                Log.Error("[Rimpsyche - Relationship] SpouseRelationUtility.GetLoveCluster: no call to GetLoveRelations found. Patch had no effect.");
        }
    }
}