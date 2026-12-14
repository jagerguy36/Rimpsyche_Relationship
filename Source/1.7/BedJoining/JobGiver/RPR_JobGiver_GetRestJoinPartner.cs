using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_JobGiver_GetRestJoinPartner : JobGiver_GetRest
    {
        public override float GetPriority(Pawn pawn)
        {
            float priority = base.GetPriority(pawn);
            return priority > 0f ? priority + 0.01f : 0f;
        }
        protected override Job TryGiveJob(Pawn pawn)
        {
            Job restJob = base.TryGiveJob(pawn);
            if (restJob == null) return restJob;
            if (pawn.Faction != Faction.OfPlayer) return restJob;
            var psyche = pawn.compPsyche();
            if (psyche?.Enabled != true) return restJob;
            if (psyche.LoversCache.Count == 0) return restJob;
            bool hasCommittedPartner = false;
            foreach (var def in psyche.LoversCache.Values)
            {
                if (RelationshipDatabase.CommittedRelationsHash.Contains(def)) { hasCommittedPartner = true; break; }
            }
            if (!hasCommittedPartner) return restJob;
            if (pawn.CurJob?.def == DefOfRPR.RPR_JoinInBed) return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, pawn.CurJob.targetA); //Keep the stay
            if (pawn.InBed()) return restJob;
            //Vanilla gives a ground spot instead of a bed in these cases
            Lord lord = pawn.GetLord();
            if (lord != null && lord.CurLordToil != null && !lord.CurLordToil.AllowRestingInBed) return restJob;
            if (pawn.IsWildMan() || (pawn.InMentalState && !pawn.MentalState.AllowRestingInBed)) return restJob;
            //Will sleep in bed
            DirectPawnRelation directPawnRelation = RPR_BedJoiningUtility.ChooseJoinBedPartner(pawn, out Building_Bed joinBed, out bool sleepOnly); //check joinability and willingness
            if (directPawnRelation == null) return restJob;
            if (sleepOnly) return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBed, joinBed); //join in bed without lovin
            return TryGiveJoinInBedJob(joinBed, pawn, directPawnRelation.otherPawn) ?? restJob;
        }
        //Sex mods patch point
        public static Job TryGiveJoinInBedJob(Building_Bed bed, Pawn pawn, Pawn partner)
        {
            if (Rand.Chance(Mathf.Clamp01(RPR_BedJoiningUtility.JoinInBedReceptiveFactor(partner))))
            {
                return JobMaker.MakeJob(DefOfRPR.RPR_JoinInBedLovin, partner, bed);
            }
            return null;
        }
    }
}
