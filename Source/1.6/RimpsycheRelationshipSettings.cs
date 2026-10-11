using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationshipSettings : ModSettings
    {
        public static bool EnableHookupNudity = false;
        public static bool PermissiveInterruptibleJobs = false;
        //Allow RJW style scan for hookup.
        //If this is false, then all hookup interaction for pawns with CompPsyche is gated behind the RPR intearction.
        //This means there will be no prisoner sex or guest sex etc, because the RPR activities only allows colonists
        public static bool RJW_AllowNonInteractionHookups = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref PermissiveInterruptibleJobs, "PermissiveInterruptibleJobs", false);
            Scribe_Values.Look(ref RJW_AllowNonInteractionHookups, "RJW_AllowNonInteractionHookups", true);
        }
    }
}
