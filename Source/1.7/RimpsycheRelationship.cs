using System;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationship : Mod
    {
        public static RimpsycheRelationshipSettings settings;
        public const string CoreRequirement = "1.1.2";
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
        private const float TopMargin = 12f;
        private const float ColumnGap = 24f;

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Color oldColor = GUI.color;
            Rect outerRect = inRect.ContractedBy(10f);
            bool scrollBarVisible = totalContentHeight > outerRect.height;
            var scrollViewTotal = new Rect(0f, 0f, outerRect.width - (scrollBarVisible ? ScrollBarWidthMargin : 0f), totalContentHeight);
            Widgets.BeginScrollView(outerRect, ref scrollPosition, scrollViewTotal);

            float columnWidth = (scrollViewTotal.width - ColumnGap) / 2f;

            //=====Notifications: casual relations | hangouts and dates=====
            var listing_Standard = new Listing_Standard();
            listing_Standard.Begin(new Rect(0f, TopMargin, scrollViewTotal.width, 9999f));

            //Notifications
            listing_Standard.Label("RimpsycheRelationshipSectionNotifications".Translate());
            listing_Standard.GapLine(6f);
            listing_Standard.Gap(6f);
            float y = TopMargin + listing_Standard.CurHeight;
            listing_Standard.End();

            var leftColumn = new Listing_Standard();
            leftColumn.Begin(new Rect(0f, y, columnWidth, 9999f));
            leftColumn.Label("RimpsycheRelationshipCasualNotification".Translate(), tooltip: "RimpsycheRelationshipCasualNotificationTooltip".Translate());
            if (leftColumn.RadioButton("RimpsycheRelationshipCasualNotification_Off".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Off, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Off;
            if (leftColumn.RadioButton("RimpsycheRelationshipCasualNotification_Message".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Message, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Message;
            if (leftColumn.RadioButton("RimpsycheRelationshipCasualNotification_Letter".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Letter, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Letter;
            float leftHeight = leftColumn.CurHeight;
            leftColumn.End();

            var rightColumn = new Listing_Standard();
            rightColumn.Begin(new Rect(columnWidth + ColumnGap, y, columnWidth, 9999f));
            rightColumn.Label("RimpsycheRelationshipActivityNotification".Translate());
            rightColumn.CheckboxLabeled("RimpsycheRelationshipNotifyHangout".Translate(), ref RimpsycheRelationshipSettings.RPR_NotifyHangout, "RimpsycheRelationshipNotifyHangoutTooltip".Translate());
            rightColumn.Gap(6f);
            rightColumn.CheckboxLabeled("RimpsycheRelationshipNotifyDate".Translate(), ref RimpsycheRelationshipSettings.RPR_NotifyDate, "RimpsycheRelationshipNotifyDateTooltip".Translate());
            float rightHeight = rightColumn.CurHeight;
            rightColumn.End();
            y += Mathf.Max(leftHeight, rightHeight) + 18f;

            //=====Hangouts | Romance=====
            leftColumn = new Listing_Standard();
            leftColumn.Begin(new Rect(0f, y, columnWidth, 9999f));

            //Hangouts
            leftColumn.Label("RimpsycheRelationshipSectionHangouts".Translate());
            leftColumn.GapLine(6f);
            leftColumn.Gap(6f);
            leftColumn.CheckboxLabeled("RimpsycheRelationshipUseFriendlyHangout".Translate(), ref RimpsycheRelationshipSettings.RPR_UseFriendlyHangout, "RimpsycheRelationshipUseFriendlyHangoutTooltip".Translate());
            leftColumn.Gap(6f);
            if (RimpsycheRelationshipSettings.RPR_UseFriendlyHangout)
            {
                leftColumn.Label("RimpsycheRelationshipFriendlyHangoutChance".Translate(RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance.ToString("0.0")) + " " + "RimpsycheRelationshipDefaultMultiplier".Translate(RimpsycheRelationshipSettings.FriendlyHangoutChanceDefault.ToString("0.0")).Colorize(Color.grey), tooltip: "RimpsycheRelationshipFriendlyHangoutChanceTooltip".Translate());
                RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance = Mathf.Round(leftColumn.Slider(RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance, 1f, 5f) * 10f) / 10f;
            }
            else
            {
                GUI.color = Color.grey;
                leftColumn.Label("RimpsycheRelationshipFriendlyHangoutChance".Translate(RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance.ToString("0.0")) + " " + "RimpsycheRelationshipDefaultMultiplier".Translate(RimpsycheRelationshipSettings.FriendlyHangoutChanceDefault.ToString("0.0")).Colorize(Color.grey), tooltip: "RimpsycheRelationshipFriendlyHangoutChanceTooltip".Translate());
                GUI.color = oldColor;
            }
            leftColumn.Gap(18f);

            leftHeight = leftColumn.CurHeight;
            leftColumn.End();

            rightColumn = new Listing_Standard();
            rightColumn.Begin(new Rect(columnWidth + ColumnGap, y, columnWidth, 9999f));

            //Romance
            rightColumn.Label("RimpsycheRelationshipSectionRomance".Translate());
            rightColumn.GapLine(6f);
            rightColumn.Gap(6f);
            rightColumn.Label("RimpsycheRelationshipFlirtChance".Translate(RimpsycheRelationshipSettings.RPR_FlirtChance.ToString("0.0")) + " " + "RimpsycheRelationshipDefaultMultiplier".Translate(RimpsycheRelationshipSettings.FlirtChanceDefault.ToString("0.0")).Colorize(Color.grey), tooltip: "RimpsycheRelationshipFlirtChanceTooltip".Translate());
            RimpsycheRelationshipSettings.RPR_FlirtChance = Mathf.Round(rightColumn.Slider(RimpsycheRelationshipSettings.RPR_FlirtChance, 0.5f, 2f) * 10f) / 10f;
            rightColumn.Gap(6f);
            rightColumn.CheckboxLabeled("RimpsycheRelationshipHookupGenderDiff".Translate(), ref RimpsycheRelationshipSettings.RPR_HookupGenderDiff, "RimpsycheRelationshipHookupGenderDiffTooltip".Translate());
            rightColumn.Gap(6f);
            if (WBRLoaded)
            {
                GUI.color = Color.grey;
                rightColumn.Label("RimpsycheRelationshipDistantPartnersFindOutChance".Translate(0.25f.ToStringPercent()), tooltip: "RimpsycheRelationshipDistantPartnersFindOutChanceWBRTooltip".Translate()); //WBR's fixed chance.
                GUI.color = oldColor;
            }
            else
            {
                rightColumn.Label("RimpsycheRelationshipDistantPartnersFindOutChance".Translate(RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance.ToStringPercent()) + " " + "RimpsycheRelationshipDefaultValue".Translate(RimpsycheRelationshipSettings.DistantPartnersFindOutChanceDefault.ToStringPercent()).Colorize(Color.grey), tooltip: "RimpsycheRelationshipDistantPartnersFindOutChanceTooltip".Translate());
                RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance = Mathf.Round(rightColumn.Slider(RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance, 0f, 1f) * 100f) / 100f;
            }
            rightColumn.Gap(6f);
            rightColumn.CheckboxLabeled("RimpsycheRelationshipRomanceJoinSooner".Translate(), ref RimpsycheRelationshipSettings.RPR_RomanceJoinSooner, "RimpsycheRelationshipRomanceJoinSoonerTooltip".Translate());
            rightColumn.Gap(18f);

            rightHeight = rightColumn.CurHeight;
            rightColumn.End();
            y += Mathf.Max(leftHeight, rightHeight);

            //=====Full width=====
            listing_Standard = new Listing_Standard();
            listing_Standard.Begin(new Rect(0f, y, scrollViewTotal.width, 9999f));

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
                RimpsycheRelationshipSettings.RPR_FriendlyHangoutChance = RimpsycheRelationshipSettings.FriendlyHangoutChanceDefault;
                RimpsycheRelationshipSettings.RPR_FlirtChance = RimpsycheRelationshipSettings.FlirtChanceDefault;
                RimpsycheRelationshipSettings.RPR_DistantPartnersFindOutChance = RimpsycheRelationshipSettings.DistantPartnersFindOutChanceDefault;
            }
            listing_Standard.Gap(12f);

            totalContentHeight = y + listing_Standard.CurHeight;
            listing_Standard.End();
            Widgets.EndScrollView();
        }
    }
}
