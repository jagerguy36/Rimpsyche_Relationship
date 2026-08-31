using RimWorld;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship.Hangout.SocializeTogether
{
    public class RPR_SocializeTogether_JobGiver : ThinkNode_JobGiver
    {
        protected override Job TryGiveJob(Pawn pawn)
        {
            Lord lord = pawn.GetLord();
            if (lord?.LordJob is not RPR_SocializeTogether_HangoutLord lordJob)
                return null;

            Thing table = lordJob.Table;
            if (table == null || !table.Spawned)
            {
                lord.Notify_PawnLost(pawn, PawnLostCondition.Undefined);
                return null;
            }

            // Re-entry during the dining phase means the original job died.
            // Restarting from food pickup would be nonsense; bail instead.
            if (lord.CurLordToil is RPR_SocializeTogether_LordToil)
            {
                lord.Notify_PawnLost(pawn, PawnLostCondition.Undefined);
                return null;
            }

            if (!lordJob.TryClaimChair(pawn, out Building chair))
            {
                lord.Notify_PawnLost(pawn, PawnLostCondition.Undefined);
                return null;
            }

            if (!FoodUtility.TryFindBestFoodSourceFor(pawn, pawn, false,
                    out Thing food, out ThingDef foodDef, false, false))
            {
                lord.Notify_PawnLost(pawn, PawnLostCondition.Undefined);
                return null;
            }

            Job job = JobMaker.MakeJob(DefOfRPR.RPR_HO_SocializeTogether, food, chair, table);
            job.count = FoodUtility.WillIngestStackCountOf(pawn, foodDef,
                FoodUtility.GetNutrition(pawn, food, foodDef));
            return job;
        }
    }

}
