using System;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationship : Mod
    {
        public static RimpsycheRelationshipSettings settings;
        public const string CoreRequirement = "1.1.1";
        public static string currentVersion;
        public static bool WBRLoaded = false;
        public RimpsycheRelationship(ModContentPack content) : base(content)
        {
            currentVersion = content.ModMetaData.ModVersion;
            settings = GetSettings<RimpsycheRelationshipSettings>();
            if (ModLister.GetActiveModWithIdentifier("maux36.rimpsyche", ignorePostfix: true) == null)
            {
                Log.Error("[Rimpsyche - Relationship] Rimpsyche not loaded. The dependency was not met and the game will not run correctly");
            }
            var RimpsycheVersion = new Version(Rimpsyche.currentVersion);
            if (RimpsycheVersion < new Version(CoreRequirement))
            {
                Log.Error($"[Rimpsyche - Relationship] Rimpsyche - Relationship version {currentVersion} requires Rimpsyche Core version {CoreRequirement} or above. Your Core ({RimpsycheVersion}) needs to be updated or you will experience errors. If Steam does not automatically update your mod, you can try un-subbing and re-subbing to force the update.");
                DelayedErrorWindowRequest.Add($"Rimpsyche - Relationship version {currentVersion} requires Rimpsyche Personality Core version {CoreRequirement} or above.\n\nYour Personality Core ({RimpsycheVersion}) needs to be updated or you will experience errors.\n\nIf Steam does not automatically update your mod, you can try un-subbing and re-subbing to force the update.", "[Rimpsyche - Relationship] Core Version Mismatch");
            }
            if (Rimpsyche_Utility.IsModActive("maux36.rimpsyche.relationship.ql"))
            {
                Log.Message("[Rimpsyche - Relationship] QuickLove Addon loaded");
                RimpsycheRelationshipSettings.EnableHookupNudity = true;
            }
            if (Rimpsyche_Utility.IsModActive("divineDerivative.Romance"))
            {
                WBRLoaded = true;
            }
        }
        public override string SettingsCategory()
        {
            return "RimpsycheRelationshipSettingCategory".Translate();
        }
        private static Vector2 scrollPosition = Vector2.zero;
        private static float totalContentHeight = 900f;
        private const float ScrollBarWidthMargin = 18f;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Color oldColor = GUI.color;
            Rect outerRect = inRect.ContractedBy(10f);
            bool scrollBarVisible = totalContentHeight > outerRect.height;
            var scrollViewTotal = new Rect(0f, 0f, outerRect.width - (scrollBarVisible ? ScrollBarWidthMargin : 0f), totalContentHeight);
            Widgets.BeginScrollView(outerRect, ref scrollPosition, scrollViewTotal);

            var listing_Standard = new Listing_Standard();
            listing_Standard.Begin(new Rect(0f, 0f, scrollViewTotal.width, 9999f));
            listing_Standard.Gap(12f);

            //Notifications
            listing_Standard.Label("RimpsycheRelationshipSectionNotifications".Translate());
            listing_Standard.GapLine(6f);
            listing_Standard.Gap(6f);
            listing_Standard.Label("RimpsycheRelationshipCasualNotification".Translate(), tooltip: "RimpsycheRelationshipCasualNotificationTooltip".Translate());
            if (listing_Standard.RadioButton("RimpsycheRelationshipCasualNotification_Off".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Off, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Off;
            if (listing_Standard.RadioButton("RimpsycheRelationshipCasualNotification_Message".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Message, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Message;
            if (listing_Standard.RadioButton("RimpsycheRelationshipCasualNotification_Letter".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Letter, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Letter;
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipNotifyHangout".Translate(), ref RimpsycheRelationshipSettings.RPR_NotifyHangout, "RimpsycheRelationshipNotifyHangoutTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipNotifyDate".Translate(), ref RimpsycheRelationshipSettings.RPR_NotifyDate, "RimpsycheRelationshipNotifyDateTooltip".Translate());
            listing_Standard.Gap(18f);

            //Hangouts
            listing_Standard.Label("RimpsycheRelationshipSectionHangouts".Translate());
            listing_Standard.GapLine(6f);
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipUseFriendlyHangout".Translate(), ref RimpsycheRelationshipSettings.RPR_UseFriendlyHangout, "RimpsycheRelationshipUseFriendlyHangoutTooltip".Translate());
            listing_Standard.Gap(6f);
            if (RimpsycheRelationshipSettings.RPR_UseFriendlyHangout)
            {
                RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance = Mathf.Round(listing_Standard.SliderLabeled("RimpsycheRelationshipFriendlyHangoutChance".Translate(RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance.ToString("0.0")), RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance, 1f, 5f, tooltip: "RimpsycheRelationshipFriendlyHangoutChanceTooltip".Translate()) * 10f) / 10f;
            }
            else
            {
                GUI.color = Color.grey;
                listing_Standard.Label("RimpsycheRelationshipFriendlyHangoutChance".Translate(RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance.ToString("0.0")), tooltip: "RimpsycheRelationshipFriendlyHangoutChanceTooltip".Translate());
                GUI.color = oldColor;
            }
            listing_Standard.Gap(18f);

            //Romance
            listing_Standard.Label("RimpsycheRelationshipSectionRomance".Translate());
            listing_Standard.GapLine(6f);
            listing_Standard.Gap(6f);
            RimpsycheRelationshipSettings.RPR_FlirtChance = Mathf.Round(listing_Standard.SliderLabeled("RimpsycheRelationshipFlirtChance".Translate(RimpsycheRelationshipSettings.RPR_FlirtChance.ToString("0.0")), RimpsycheRelationshipSettings.RPR_FlirtChance, 0.5f, 2f, tooltip: "RimpsycheRelationshipFlirtChanceTooltip".Translate()) * 10f) / 10f;
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipHookupGenderDiff".Translate(), ref RimpsycheRelationshipSettings.RPR_HookupGenderDiff, "RimpsycheRelationshipHookupGenderDiffTooltip".Translate());
            listing_Standard.Gap(6f);
            if (WBRLoaded)
            {
                GUI.color = Color.grey;
                listing_Standard.Label("RimpsycheRelationshipDistantPartnersFindOutChance".Translate(0.25f.ToStringPercent()), tooltip: "RimpsycheRelationshipDistantPartnersFindOutChanceWBRTooltip".Translate()); //WBR's fixed chance.
                GUI.color = oldColor;
            }
            else
            {
                RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance = Mathf.Round(listing_Standard.SliderLabeled("RimpsycheRelationshipDistantPartnersFindOutChance".Translate(RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance.ToStringPercent()), RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance, 0f, 1f, tooltip: "RimpsycheRelationshipDistantPartnersFindOutChanceTooltip".Translate()) * 100f) / 100f;
            }
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipRomanceJoinSooner".Translate(), ref RimpsycheRelationshipSettings.RPR_RomanceJoinSooner, "RimpsycheRelationshipRomanceJoinSoonerTooltip".Translate());
            listing_Standard.Gap(18f);

            //Prisoners and slaves
            listing_Standard.Label("RimpsycheRelationshipSectionPrisonersSlaves".Translate());
            listing_Standard.GapLine(6f);
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipAllowColonistPrisoner".Translate(), ref RimpsycheRelationshipSettings.RPR_AllowRelationColonistPrisoner, "RimpsycheRelationshipAllowColonistPrisonerTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipAllowPrisonerPrisoner".Translate(), ref RimpsycheRelationshipSettings.RPR_AllowRelationPrisonerPrisoner, "RimpsycheRelationshipAllowPrisonerPrisonerTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipAllowSlaveJoinInBed".Translate(), ref RimpsycheRelationshipSettings.RPR_AllowSlaveJoinInBed, "RimpsycheRelationshipAllowSlaveJoinInBedTooltip".Translate());
            listing_Standard.Gap(18f);

            //Mod integration
            listing_Standard.Label("RimpsycheRelationshipSectionModIntegration".Translate());
            listing_Standard.GapLine(6f);
            listing_Standard.Gap(6f);
            if (ModsConfig.IsActive("rim.job.world"))
            {
                listing_Standard.CheckboxLabeled("RimpsycheRelationshipRJWIntegrateSelection".Translate(), ref RimpsycheRelationshipSettings.RPR_RJW_IntegrateSelection, "RimpsycheRelationshipRJWIntegrateSelectionTooltip".Translate());
            }
            else
            {
                GUI.color = Color.grey;
                listing_Standard.Label("RimpsycheRelationshipRJWIntegrateSelection".Translate(), tooltip: "RimpsycheRelationshipRJWIntegrateSelectionDisabledTooltip".Translate());
                GUI.color = oldColor;
            }
            listing_Standard.Gap(6f);
            if (ModsConfig.IsActive("LovelyDovey.Sex.WithEuterpe"))
            {
                listing_Standard.CheckboxLabeled("RimpsycheRelationshipIntimacyIntegrateSelection".Translate(), ref RimpsycheRelationshipSettings.RPR_Intimacy_IntegrateSelection, "RimpsycheRelationshipIntimacyIntegrateSelectionTooltip".Translate());
            }
            else
            {
                GUI.color = Color.grey;
                listing_Standard.Label("RimpsycheRelationshipIntimacyIntegrateSelection".Translate(), tooltip: "RimpsycheRelationshipIntimacyIntegrateSelectionDisabledTooltip".Translate());
                GUI.color = oldColor;
            }
            listing_Standard.Gap(24f);

            if (listing_Standard.ButtonText("RimpsycheRelationshipDefaultSetting".Translate(), "RimpsycheRelationshipDefaultSettingTooltip".Translate()))
            {
                RimpsycheRelationshipSettings.RPR_RJW_IntegrateSelection = true;
                RimpsycheRelationshipSettings.RPR_Intimacy_IntegrateSelection = true;
                RimpsycheRelationshipSettings.RPR_AllowRelationColonistPrisoner = false;
                RimpsycheRelationshipSettings.RPR_AllowRelationPrisonerPrisoner = false;
                RimpsycheRelationshipSettings.RPR_RomanceJoinSooner = true;
                RimpsycheRelationshipSettings.RPR_AllowSlaveJoinInBed = false;
                RimpsycheRelationshipSettings.RPR_HookupGenderDiff = true;
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Message;
                RimpsycheRelationshipSettings.RPR_NotifyHangout = false;
                RimpsycheRelationshipSettings.RPR_NotifyDate = false;
                RimpsycheRelationshipSettings.RPR_UseFriendlyHangout = true;
                RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance = 1f;
                RimpsycheRelationshipSettings.RPR_FlirtChance = 1f;
                RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance = 0.25f;
            }
            listing_Standard.Gap(12f);

            totalContentHeight = listing_Standard.CurHeight;
            listing_Standard.End();
            Widgets.EndScrollView();
        }
    }
}
