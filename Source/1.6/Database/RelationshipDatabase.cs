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
        static RelationshipDatabase()
        {
            Initialize();
        }
        public static void Initialize()
        {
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
            HookupJobDefs.Add(DefOfRPR.RPR_BedQuickie);
            HookupJobDefs.Add(DefOfRPR.RPR_BedLovin);
            foreach (var jobdef in HookupJobDefs)
            {
                HookupJobHashes.Add(jobdef.shortHash);
            }
        }
    }

}
