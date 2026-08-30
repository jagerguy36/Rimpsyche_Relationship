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
        }
    }

}
