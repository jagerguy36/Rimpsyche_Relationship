using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationship : Mod
    {
        public static RimpsycheRelationshipSettings settings;
        public static bool WBRLoaded = false;
        public RimpsycheRelationship(ModContentPack content) : base(content)
        {
            settings = GetSettings<RimpsycheRelationshipSettings>();
            if (ModLister.GetActiveModWithIdentifier("maux36.rimpsyche", ignorePostfix: true) == null)
            {
                Log.Error("[Rimpsyche - Relationship] Rimpsyche not loaded. The dependency was not met and the game will not run correctly");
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
        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing_Standard = new Listing_Standard();
            listing_Standard.Begin(inRect.ContractedBy(10f));
            listing_Standard.Gap(12f);

            listing_Standard.CheckboxLabeled("RimpsycheRelationshipAllowColonistPrisoner".Translate(), ref RimpsycheRelationshipSettings.RPR_AllowRelationColonistPrisoner, "RimpsycheRelationshipAllowColonistPrisonerTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipAllowPrisonerPrisoner".Translate(), ref RimpsycheRelationshipSettings.RPR_AllowRelationPrisonerPrisoner, "RimpsycheRelationshipAllowPrisonerPrisonerTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipAllowSlaveJoinInBed".Translate(), ref RimpsycheRelationshipSettings.RPR_AllowSlaveJoinInBed, "RimpsycheRelationshipAllowSlaveJoinInBedTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipRomanceJoinSooner".Translate(), ref RimpsycheRelationshipSettings.RPR_RomanceJoinSooner, "RimpsycheRelationshipRomanceJoinSoonerTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.CheckboxLabeled("RimpsycheRelationshipHookupGenderDiff".Translate(), ref RimpsycheRelationshipSettings.RPR_HookupGenderDiff, "RimpsycheRelationshipHookupGenderDiffTooltip".Translate());
            listing_Standard.Gap(6f);
            listing_Standard.Label("RimpsycheRelationshipCasualNotification".Translate(), tooltip: "RimpsycheRelationshipCasualNotificationTooltip".Translate());
            if (listing_Standard.RadioButton("RimpsycheRelationshipCasualNotification_Off".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Off, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Off;
            if (listing_Standard.RadioButton("RimpsycheRelationshipCasualNotification_Message".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Message, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Message;
            if (listing_Standard.RadioButton("RimpsycheRelationshipCasualNotification_Letter".Translate(), RimpsycheRelationshipSettings.RPR_CasualNotification == CasualNotificationMode.Letter, 12f))
                RimpsycheRelationshipSettings.RPR_CasualNotification = CasualNotificationMode.Letter;
            listing_Standard.Gap(6f);
            Color oldColor = GUI.color;
            if (ModsConfig.IsActive("rim.job.world"))
            {
                listing_Standard.CheckboxLabeled("RimpsycheRelationshipRJWIntegrateSelection".Translate(), ref RimpsycheRelationshipSettings.RPR_RJW_IntegrateSelection, "RimpsycheRelationshipRJWIntegrateSelectionTooltip".Translate());
                listing_Standard.Gap(6f);
            }
            else
            {
                GUI.color = Color.grey;
                listing_Standard.Label("RimpsycheRelationshipRJWIntegrateSelection".Translate(), tooltip: "RimpsycheRelationshipRJWIntegrateSelectionDisabledTooltip".Translate());
                GUI.color = oldColor;
                listing_Standard.Gap(6f);
            }
            if (ModsConfig.IsActive("LovelyDovey.Sex.WithEuterpe"))
            {
                listing_Standard.CheckboxLabeled("RimpsycheRelationshipIntimacyIntegrateSelection".Translate(), ref RimpsycheRelationshipSettings.RPR_Intimacy_IntegrateSelection, "RimpsycheRelationshipIntimacyIntegrateSelectionTooltip".Translate());
                listing_Standard.Gap(6f);
            }
            else
            {
                GUI.color = Color.grey;
                listing_Standard.Label("RimpsycheRelationshipIntimacyIntegrateSelection".Translate(), tooltip: "RimpsycheRelationshipIntimacyIntegrateSelectionDisabledTooltip".Translate());
                GUI.color = oldColor;
                listing_Standard.Gap(6f);
            }
            listing_Standard.Gap(18f);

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
            }

            listing_Standard.End();
        }
    }
}
