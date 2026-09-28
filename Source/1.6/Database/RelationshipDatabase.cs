using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [StaticConstructorOnStartup]
    public class RelationshipDatabase
    {
        public static HashSet<int> InterruptibleJobHashSet = new();
        public static HashSet<JobDef> HookupJobDefs = new();
        public static HashSet<ushort> HookupJobHashes = new();
        public static HashSet<ushort> FlirtedOpinionThoughtsHash = new();

        public static HashSet<int> NonBuddyLoveRelationsHash = [];
        public static HashSet<int> NonCommittedRelationsHash = [];
        public static HashSet<int> LoveRelationsHash = [];
        public static HashSet<int> ExRelationsHash = [];

        static RelationshipDatabase()
        {
            Initialize();
        }
        public static void Initialize()
        {
            PregnancyUtility.BeingFatherWeightPerRelation.Add(DefOfRPR.RPR_Lovefriend, 0.15f);
            foreach (var jobDefName in DefDatabase<RimpsycheStringListDef>.GetNamed("RPR_InterruptibleJobs")?.strings)
            {
                var jobdef = DefDatabase<JobDef>.GetNamed(jobDefName, false);
                if (jobdef != null)
                {
                    InterruptibleJobHashSet.Add(jobdef.shortHash);
                }
            }
            HookupJobDefs.Add(DefOfRPR.RPR_Necking);
            HookupJobDefs.Add(DefOfRPR.RPR_Quickie);
            HookupJobDefs.Add(DefOfRPR.RPR_BedLovin);
            foreach (var jobdef in HookupJobDefs)
            {
                HookupJobHashes.Add(jobdef.shortHash);
            }
            FlirtedOpinionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Initiator.shortHash);
            FlirtedOpinionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Recipient.shortHash);

            //Romantic relations minus lovebuddy
            NonBuddyLoveRelationsHash.Add(DefOfRPR.RPR_Sweetheart.shortHash);
            NonBuddyLoveRelationsHash.Add(DefOfRPR.RPR_Date.shortHash);
            NonBuddyLoveRelationsHash.Add(DefOfRPR.RPR_Lovefriend.shortHash);
            NonBuddyLoveRelationsHash.Add(PawnRelationDefOf.Lover.shortHash);
            NonBuddyLoveRelationsHash.Add(PawnRelationDefOf.Fiance.shortHash);
            NonBuddyLoveRelationsHash.Add(PawnRelationDefOf.Spouse.shortHash);

            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy.shortHash);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Sweetheart.shortHash);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Date.shortHash);

            LoveRelationsHash.Add(DefOfRPR.RPR_Lovebuddy.shortHash);
            LoveRelationsHash.Add(DefOfRPR.RPR_Sweetheart.shortHash);
            LoveRelationsHash.Add(DefOfRPR.RPR_Date.shortHash);
            LoveRelationsHash.Add(DefOfRPR.RPR_Lovefriend.shortHash);
            LoveRelationsHash.Add(PawnRelationDefOf.Lover.shortHash);
            LoveRelationsHash.Add(PawnRelationDefOf.Fiance.shortHash);
            LoveRelationsHash.Add(PawnRelationDefOf.Spouse.shortHash);

            ExRelationsHash.Add(PawnRelationDefOf.ExLover.shortHash);
            ExRelationsHash.Add(PawnRelationDefOf.ExSpouse.shortHash);

            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovebuddy);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Sweetheart);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Date);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovefriend);

            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Lovebuddy, 8 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Sweetheart, 12 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Date, 15 * 60000);
        }
    }

}
