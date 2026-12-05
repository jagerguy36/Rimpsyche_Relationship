using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_LovinUtility
    {
        //Requirements + either one wants to propose
        public static bool WantsAndCanDoLovin(Pawn pawn, Pawn partner)
        {
            if (!CanHookupNow(pawn, partner)) return false;
            if (!NeedyForHookup(pawn) && !NeedyForHookup(partner)) return false;
            return true;
        }
        //Hard requirements. !Sex mods patch point
        public static bool CanHookupNow(Pawn pawn, Pawn partner, bool joinInBed = false)
        {
            Log.Message($"CanHookupNow called. {pawn.LabelShort} -> {partner.LabelShort}");
            if (!PawnCanLoveNow(pawn) || !PawnCanLoveNow(partner)) return false;
            if (!pawn.health.capacities.CanBeAwake || !partner.health.capacities.CanBeAwake) return false; // JoinInBed does not go through CanDoActivitiesNow (and its PawnHealthyEnough that checks PawnHealthState.Mobile), so we check it here.
            if (!pawn.CanReserve(partner) || !partner.CanReserve(pawn)) return false;
            if (!IdeoAllowsLovin(pawn, partner)) return false;
            return true;
        }
        private static bool PawnCanLoveNow(Pawn pawn)
        {
            return pawn.mindState.canLovinTick <= Find.TickManager.TicksGame;
        }
        //The proposer wants it enough to suggest a hookup. !Sex mods patch point
        public static bool NeedyForHookup(Pawn pawn)
        {
            Log.Message($"NeedyForHookup called. {pawn.LabelShort}");
            return GetSexNeed(pawn) <= 0.5f;
        }
        //The initiator would choose a steamy approach. !Sex mods patch point
        public static bool InitiatorWillingForSteamy(Pawn initiator, Pawn recipient)
        {
            return RPR_Utility.RomanceWorker.RandomSelectionWeight(initiator, recipient) > 0f;
        }
        //The recipient is open to a steamy approach. !Sex mods patch point
        public static bool RecipientWillingForSteamy(Pawn initiator, Pawn recipient)
        {
            return RPR_Utility.RomanceWorker.RandomSelectionWeight(recipient, initiator) > 0f;
        }
        public static bool IdeoAllowsLovin(Pawn initiator, Pawn recipient)
        {
            return BedUtility.WillingToShareBed(initiator, recipient);
        }
        // !Sex mods patch point
        public static float GetSexNeed(Pawn pawn)
        {
            //MilestoeHourTick: infinite at age 0, 36H at prime, 180H at old age.
            //Vanilla lovin MTB base is 12H, but it only rolls while in bed, so actual lovin happens about every ~36H. (44H~30H depending on the opinion)
            float milestoneHourTick = 36f * LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn) * 2500f;
            float tickDiff = Find.TickManager.TicksGame - pawn.mindState.canLovinTick;
            if (tickDiff <= 0f)
            {
                Log.Message($"GetSexNeed called for Pawn {pawn.LabelShort}: 1 (canlovinTick : {pawn.mindState.canLovinTick})");
                return 1f;
            }
            else
            {
                Log.Message($"GetSexNeed called for Pawn {pawn.LabelShort}: {Mathf.Max(0f, 1f - 0.5f * tickDiff / milestoneHourTick)} (canlovinTick : {pawn.mindState.canLovinTick})");
                return Mathf.Max(0f, 1f - 0.5f * tickDiff / milestoneHourTick);
                // right on canLovinTick --> 1
                // milestoneHourTick past canLovinTick --> 0.5
                // two milestoneHourtick past canLovinTick --> 0
                // This means prime age pawn takes 3 days to deplete the need completely.

            }
        }
        // For Steamy flirt. Small factor. !Sex mods patch point
        public static float SteamyNeedFactor(Pawn pawn) //0.9~1
        {
            return 1f - 0.1f * GetSexNeed(pawn); //Vanilla's synthetic need rests at 0 for pawns who aren't having lovin, so penalty only.
        }
        //Same as  1/vanillaMtb (* sexdrive)
        public static float GetSexdrive(Pawn pawn)
        {
            return 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(pawn); //바닐라: Flat hill (0 > 1 > 1 > 0.2) 페널티로만 작용. Sexuality Module adjusts this
        }
        // For Steamy flirt. Adjusted factor.
        public static float SteamySexdriveFactor(Pawn pawn) //0 ~ [1] ~ 1.25 cap
        {
            var drive = GetSexdrive(pawn);
            return 1.25f * drive / (drive + 0.25f);
        }
        public static float SoftSexdriveFactor(Pawn pawn) //0 ~ [1] ~ 1.25 cap
        {
            var drive = GetSexdrive(pawn);
            return 2f * drive / (drive + 1f);
        }
        private const float SatisfactionDrop = 0.5f;
        public static float DesireFactor(Pawn pawn) //0.5~sexdrive (sd>1) | sexdrive-0.5~sexdrive (0.5~1) | 0~sexdrive (sd<0.5)
        {
            float rawDrive = GetSexdrive(pawn);
            float drive = 2f * rawDrive / (rawDrive + 1f); //For DesireFActor. Adjusted factor.
            float hunger = 1f - GetSexNeed(pawn); // 0 satisfied, 1 starved
            float satisfied = Mathf.Clamp(drive - SatisfactionDrop, 0f, 1f - SatisfactionDrop);
            return Mathf.Lerp(satisfied, drive, hunger);
        }
        private const float ReceptiveDrop = 0.25f;
        public static float ReceptiveFactor(Pawn pawn)
        {
            return ReceptiveFactor(pawn, GetSexdrive(pawn));
        }
        public static float ReceptiveFactor(Pawn pawn, float rawDrive) //Committed partners. 0.75~1 at drive 1
        {
            float drive = 2f * rawDrive / (rawDrive + 1f);
            float hunger = 1f - GetSexNeed(pawn);
            float satisfied = Mathf.Clamp(drive - ReceptiveDrop, 0f, 1f - ReceptiveDrop);
            return Mathf.Lerp(satisfied, drive, hunger);
        }
        //Vanilla Code Reference. Sexuality transpiles this by name.
        public static int GenerateRandomMinTicksToNextLovin(Pawn pawn)
        {
            if (DebugSettings.alwaysDoLovin)
            {
                return 100;
            }

            float num = JobDriver_Lovin.LovinIntervalHoursFromAgeCurve.Evaluate(pawn.ageTracker.AgeBiologicalYearsFloat);
            if (ModsConfig.BiotechActive && pawn.genes != null)
            {
                foreach (Gene item in pawn.genes.GenesListForReading)
                {
                    num *= item.def.lovinMTBFactor;
                }
            }

            foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
            {
                HediffComp_GiveLovinMTBFactor hediffComp_GiveLovinMTBFactor = hediff.TryGetComp<HediffComp_GiveLovinMTBFactor>();
                if (hediffComp_GiveLovinMTBFactor != null)
                {
                    num *= hediffComp_GiveLovinMTBFactor.Props.lovinMTBFactor;
                }
            }

            num = Rand.Gaussian(num, 0.3f);
            if (num < 0.5f)
            {
                num = 0.5f;
            }

            return (int)(num * 2500f);
        }
        //Lovin record, or an ex relation.
        public static bool WasEverPhysical(Pawn pawn, CompPsyche pawnPsyche, Pawn other)
        {
            if (pawnPsyche.Relationship.HadLovinWith(other)) return true;
            List<DirectPawnRelation> relations = pawn.relations.DirectRelations;
            for (int i = 0; i < relations.Count; i++)
            {
                if (relations[i].otherPawn == other && (relations[i].def == PawnRelationDefOf.ExLover || relations[i].def == PawnRelationDefOf.ExSpouse)) return true;
            }
            return false;
        }
    }
}
