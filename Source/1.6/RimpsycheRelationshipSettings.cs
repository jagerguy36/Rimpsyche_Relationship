using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationshipSettings : ModSettings
    {
        public static bool EnableHookupNudity = false;
        //Allow RJW style scan for hookup.
        //If this is false, then all hookup interaction for pawns with CompPsyche is gated behind the RPR intearction.
        //This means there will be no prisoner sex or guest sex etc, because the RPR activities only allows colonists
        public static bool RPR_RJW_AllowNonInteractionHookups = true;
        public static bool RPR_AllowRelationColonistPrisoner = false;
        public static bool RPR_AllowRelationPrisonerPrisoner = false;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref RPR_RJW_AllowNonInteractionHookups, "RPR_RJW_AllowNonInteractionHookups", true);
            Scribe_Values.Look(ref RPR_AllowRelationColonistPrisoner, "RPR_AllowRelationColonistPrisoner", false);
            Scribe_Values.Look(ref RPR_AllowRelationPrisonerPrisoner, "RPR_AllowRelationPrisonerPrisoner", false);
        }
    }
}
