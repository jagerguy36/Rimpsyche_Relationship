using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [StaticConstructorOnStartup]
    public class RelationshipDatabase
    {
        public static HashSet<ushort> InterruptibleJobHashSet = new();
        public static HashSet<ushort> UninterruptibleDutyHash = new();
        public static HashSet<ushort> FlirtedOpinionThoughtsHash = new();

        public static HashSet<PawnRelationDef> CommittedRelationsHash = [];
        public static HashSet<PawnRelationDef> NonCommittedRelationsHash = [];
        public static HashSet<PawnRelationDef> ConsummatedRelationsHash = [];
        public static HashSet<PawnRelationDef> AboveDateRelationsHash = [];

        static RelationshipDatabase()
        {
            Initialize();
        }
        public static void Initialize()
        {
            PregnancyUtility.BeingFatherWeightPerRelation.Add(DefOfRPR.RPR_Lovefriend, 0.15f);
            foreach (var jobDefName in DefDatabase<RimpsycheStringListDef>.GetNamed("RPR_InterruptibleJobDefs")?.strings)
            {
                var jobdef = DefDatabase<JobDef>.GetNamed(jobDefName, false);
                if (jobdef != null)
                {
                    InterruptibleJobHashSet.Add(jobdef.shortHash);
                }
            }
            foreach (var jobDefName in DefDatabase<RimpsycheStringListDef>.GetNamed("RPR_UninterruptibleDutyDefs")?.strings)
            {
                var jobdef = DefDatabase<DutyDef>.GetNamed(jobDefName, false);
                if (jobdef != null)
                {
                    UninterruptibleDutyHash.Add(jobdef.shortHash);
                }
            }
            FlirtedOpinionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Initiator.shortHash);
            FlirtedOpinionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Recipient.shortHash);

            CommittedRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            CommittedRelationsHash.Add(PawnRelationDefOf.Lover);
            CommittedRelationsHash.Add(PawnRelationDefOf.Fiance);
            CommittedRelationsHash.Add(PawnRelationDefOf.Spouse);

            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Sweetheart);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Date);

            ConsummatedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy);
            ConsummatedRelationsHash.Add(DefOfRPR.RPR_Date);
            ConsummatedRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            ConsummatedRelationsHash.Add(PawnRelationDefOf.Lover);
            ConsummatedRelationsHash.Add(PawnRelationDefOf.Fiance);
            ConsummatedRelationsHash.Add(PawnRelationDefOf.Spouse);

            AboveDateRelationsHash.Add(DefOfRPR.RPR_Date);
            AboveDateRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            AboveDateRelationsHash.Add(PawnRelationDefOf.Lover);
            AboveDateRelationsHash.Add(PawnRelationDefOf.Fiance);
            AboveDateRelationsHash.Add(PawnRelationDefOf.Spouse);

            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovebuddy);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Sweetheart);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Date);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovefriend);

            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Lovebuddy, 10 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Sweetheart, 5 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Date, 5 * 60000);
            RimpsycheDatabase.RelationMaxAgeTick.Add(DefOfRPR.RPR_Sweetheart, 10 * 60000);
            RimpsycheDatabase.RelationMaxAgeTick.Add(DefOfRPR.RPR_Date, 15 * 60000);
            RimpsycheDatabase.DateThoughtDef = DefOfRPR.RPR_HadDate;
            RimpsycheDatabase.WentNowhereThoughtDef = DefOfRPR.RPR_WentNowhere;
        }
    }

}
