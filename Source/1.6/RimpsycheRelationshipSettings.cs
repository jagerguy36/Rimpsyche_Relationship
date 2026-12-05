using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationshipSettings : ModSettings
    {
        public static bool EnableHookupNudity = false;
        //Gate RJW's own casual sex partner scan for pawns with CompPsyche.
        //If this is true, the scan only returns partners the pawn already has a consummated relation with (Lovebuddy, Date, committed).
        //New hookups then have to come through the RPR flirt flow.
        public static bool RPR_RJW_IntegrateSelection = true;
        //Same for Intimacy's partner search and random seductions.
        public static bool RPR_Intimacy_IntegrateSelection = true;
        public static bool RPR_AllowRelationColonistPrisoner = false;
        public static bool RPR_AllowRelationPrisonerPrisoner = false;
        public static bool RPR_RomanceJoinSooner = true;
        public static bool RPR_AllowSlaveJoinInBed = false;
        public static bool RPR_HookupGenderDiff = true;
        public static CasualNotificationMode RPR_CasualNotification = CasualNotificationMode.Message;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref RPR_RJW_IntegrateSelection, "RPR_RJW_IntegrateSelection", true);
            Scribe_Values.Look(ref RPR_Intimacy_IntegrateSelection, "RPR_Intimacy_IntegrateSelection", true);
            Scribe_Values.Look(ref RPR_AllowRelationColonistPrisoner, "RPR_AllowRelationColonistPrisoner", false);
            Scribe_Values.Look(ref RPR_AllowRelationPrisonerPrisoner, "RPR_AllowRelationPrisonerPrisoner", false);
            Scribe_Values.Look(ref RPR_RomanceJoinSooner, "RPR_RomanceJoinSooner", true);
            Scribe_Values.Look(ref RPR_AllowSlaveJoinInBed, "RPR_AllowSlaveJoinInBed", false);
            Scribe_Values.Look(ref RPR_HookupGenderDiff, "RPR_HookupGenderDiff", true);
            Scribe_Values.Look(ref RPR_CasualNotification, "RPR_CasualNotification", CasualNotificationMode.Message);
        }
    }
    public enum CasualNotificationMode : byte
    {
        Off = 0,
        Message = 1,
        Letter = 2
    }
}
