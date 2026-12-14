using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationshipSettings : ModSettings
    {
        public static bool EnableHookupNudity = false; //For Quicklove addon

        public static CasualNotificationMode RPR_CasualNotification = CasualNotificationMode.Message;
        public static bool RPR_NotifyHangout = false;
        public static bool RPR_NotifyDate = false;

        //Slider defaults. Also shown in the settings menu.
        public const float FriendlyHangoutChanceDefault = 1f;
        public const float FlirtChanceDefault = 1f;
        public const float DistantPartnersFindOutChanceDefault = 0.25f;

        public static bool RPR_UseFriendlyHangout = true;
        public static float RPR_FriendlyHangoutChance = FriendlyHangoutChanceDefault;

        public static float RPR_FlirtChance = FlirtChanceDefault;
        public static bool RPR_HookupGenderDiff = true;
        public static float RPR_DistantPartnersFindOutChance = DistantPartnersFindOutChanceDefault;
        public static bool RPR_RomanceJoinSooner = true;

        public static bool RPR_AllowRelationColonistPrisoner = false;
        public static bool RPR_AllowRelationPrisonerPrisoner = false;
        public static bool RPR_AllowSlaveJoinInBed = false;

        //Gate RJW/Intimacy's own casual sex partner scan for pawns with CompPsyche.
        //If this is true, the scan only returns partners the pawn already has a consummated relation with (Lovebuddy, Date, committed).
        //New hookups then have to come through the RPR flirt flow.
        public static bool RPR_RJW_IntegrateSelection = true;
        public static bool RPR_Intimacy_IntegrateSelection = true;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref RPR_CasualNotification, "RPR_CasualNotification", CasualNotificationMode.Message);
            Scribe_Values.Look(ref RPR_NotifyHangout, "RPR_NotifyHangout", false);
            Scribe_Values.Look(ref RPR_NotifyDate, "RPR_NotifyDate", false);
            Scribe_Values.Look(ref RPR_UseFriendlyHangout, "RPR_UseFriendlyHangout", true);
            Scribe_Values.Look(ref RPR_FriendlyHangoutChance, "RPR_FriendlyHangoutChance", FriendlyHangoutChanceDefault);
            Scribe_Values.Look(ref RPR_FlirtChance, "RPR_FlirtChance", FlirtChanceDefault);
            Scribe_Values.Look(ref RPR_HookupGenderDiff, "RPR_HookupGenderDiff", true);
            Scribe_Values.Look(ref RPR_DistantPartnersFindOutChance, "RPR_DistantPartnersFindOutChance", DistantPartnersFindOutChanceDefault);
            Scribe_Values.Look(ref RPR_RomanceJoinSooner, "RPR_RomanceJoinSooner", true);
            Scribe_Values.Look(ref RPR_AllowRelationColonistPrisoner, "RPR_AllowRelationColonistPrisoner", false);
            Scribe_Values.Look(ref RPR_AllowRelationPrisonerPrisoner, "RPR_AllowRelationPrisonerPrisoner", false);
            Scribe_Values.Look(ref RPR_AllowSlaveJoinInBed, "RPR_AllowSlaveJoinInBed", false);
            Scribe_Values.Look(ref RPR_RJW_IntegrateSelection, "RPR_RJW_IntegrateSelection", true);
            Scribe_Values.Look(ref RPR_Intimacy_IntegrateSelection, "RPR_Intimacy_IntegrateSelection", true);
        }
    }
    public enum CasualNotificationMode : byte
    {
        Off = 0,
        Message = 1,
        Letter = 2
    }
}
