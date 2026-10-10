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

        public static HashSet<PawnRelationDef> CommittedRelationsHash = [];
        public static HashSet<PawnRelationDef> NonCommittedRelationsHash = [];
        public static HashSet<PawnRelationDef> AboveDateRelationsHash = [];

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

            CommittedRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            CommittedRelationsHash.Add(PawnRelationDefOf.Lover);
            CommittedRelationsHash.Add(PawnRelationDefOf.Fiance);
            CommittedRelationsHash.Add(PawnRelationDefOf.Spouse);

            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Sweetheart);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Date);

            AboveDateRelationsHash.Add(DefOfRPR.RPR_Date);
            AboveDateRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            AboveDateRelationsHash.Add(PawnRelationDefOf.Lover);
            AboveDateRelationsHash.Add(PawnRelationDefOf.Fiance);
            AboveDateRelationsHash.Add(PawnRelationDefOf.Spouse);

            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovebuddy);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Sweetheart);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Date);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovefriend);

            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Lovebuddy, 8 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Sweetheart, 12 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Date, 15 * 60000);
            RimpsycheDatabase.HangoutThoughtDef = DefOfRPR.RPR_HadHangout;
        }
    }

}
