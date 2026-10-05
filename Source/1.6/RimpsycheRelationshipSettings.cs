using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationshipSettings : ModSettings
    {
        public static bool EnableHookupNudity = false;
        public static bool PermissiveInterruptibleJobs = false;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref PermissiveInterruptibleJobs, "PermissiveInterruptibleJobs", true);
        }
    }
}
