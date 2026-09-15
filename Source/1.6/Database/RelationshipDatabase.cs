using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RelationshipDatabase
    {
        public static HashSet<int> InterruptibleJobHashSet = new();
        public static HashSet<JobDef> HookupJobDefs = new();
        public static HashSet<ushort> HookupJobHashes = new();
        public static HashSet<ushort> FlirtedOpinionThoughtsHash = new();
        static RelationshipDatabase()
        {
            Initialize();
        }
        public static void Initialize()
        {
            PregnancyUtility.BeingFatherWeightPerRelation.Add(DefOfRPR.RPR_Lovefriend, 0.15f);
            PregnancyUtility.BeingFatherWeightPerRelation.Add(DefOfRPR.RPR_ExLovefriend, 0.05f);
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
        }
    }

}
