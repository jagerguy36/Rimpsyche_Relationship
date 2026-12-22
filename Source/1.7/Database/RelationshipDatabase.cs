using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [StaticConstructorOnStartup]
    public class RelationshipDatabase
    {
        public static HashSet<ushort> InterruptibleJobHashSet = new();
        public static HashSet<ushort> InterruptibleRecipeHashSet = new();
        public static HashSet<ushort> ActivityAllowedDutyHash = new();
        public static HashSet<ushort> FlirtedOpinionThoughtsHash = new();
        public static HashSet<ushort> ShownInterestThoughtsHash = new();
        public static HashSet<ushort> SoftenRejectionThoughtsHash = new();

        public static HashSet<PawnRelationDef> CommittedRelationsHash = [];
        public static HashSet<PawnRelationDef> NonCommittedRelationsHash = [];
        public static HashSet<PawnRelationDef> ConsummatedRelationsHash = [];

        public static HashSet<JoyGiverDef> JoyDateJoyGiversHash = [];

        public static List<ThingDef> EatSurfaceThingDefs = [];

        static RelationshipDatabase()
        {
            Initialize();
        }
        public static void Initialize()
        {
            PregnancyUtility.BeingFatherWeightPerRelation.Add(DefOfRPR.RPR_Lovefriend, 0.15f);
            foreach (var jobDefName in DefDatabase<RimpsycheStringListDef>.GetNamed("RPR_InterruptibleJobDefs")?.strings)
            {
                var jobdef = DefDatabase<JobDef>.GetNamed(jobDefName, false);
                if (jobdef != null)
                {
                    InterruptibleJobHashSet.Add(jobdef.shortHash);
                }
            }
            foreach (var recipeDefName in DefDatabase<RimpsycheStringListDef>.GetNamed("RPR_InterruptibleRecipeDefs")?.strings)
            {
                var recipeDef = DefDatabase<RecipeDef>.GetNamed(recipeDefName, false);
                if (recipeDef != null)
                {
                    InterruptibleRecipeHashSet.Add(recipeDef.shortHash);
                }
            }
            foreach (var dutyDefName in DefDatabase<RimpsycheStringListDef>.GetNamed("RPR_ActivityAllowedDutyDefs")?.strings)
            {
                var dutyDef = DefDatabase<DutyDef>.GetNamed(dutyDefName, false);
                if (dutyDef != null)
                {
                    ActivityAllowedDutyHash.Add(dutyDef.shortHash);
                }
            }
            FlirtedOpinionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Initiator.shortHash);
            FlirtedOpinionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Recipient.shortHash);

            ShownInterestThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Initiator.shortHash);
            ShownInterestThoughtsHash.Add(DefOfRPR.RPR_FlirtedFailed_Initiator.shortHash);
            ShownInterestThoughtsHash.Add(DefOfRPR.RPR_CaughtMyEye.shortHash);

            SoftenRejectionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Initiator.shortHash);
            SoftenRejectionThoughtsHash.Add(DefOfRPR.RPR_FlirtedWith_Recipient.shortHash);

            // LovePartnerRelation
            CommittedRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            CommittedRelationsHash.Add(PawnRelationDefOf.Lover);
            CommittedRelationsHash.Add(PawnRelationDefOf.Fiance);
            CommittedRelationsHash.Add(PawnRelationDefOf.Spouse);

            // Used to calcualte forming relationship pressure and also to cull
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Sweetheart);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Date);

            // Allowed to go to hookup after dates. Also used by sex mod partner scanning
            ConsummatedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy);
            ConsummatedRelationsHash.Add(DefOfRPR.RPR_Date);
            ConsummatedRelationsHash.Add(DefOfRPR.RPR_Lovefriend);
            ConsummatedRelationsHash.Add(PawnRelationDefOf.Lover);
            ConsummatedRelationsHash.Add(PawnRelationDefOf.Fiance);
            ConsummatedRelationsHash.Add(PawnRelationDefOf.Spouse);

            foreach (var option in RPR_JoyDate_HangoutWorker.Options)
            {
                JoyDateJoyGiversHash.Add(option.joyGiver);
            }

            foreach (var thingDef in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (thingDef.surfaceType == SurfaceType.Eat) EatSurfaceThingDefs.Add(thingDef);
            }

            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovebuddy);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Sweetheart);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Date);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovefriend);

            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Lovebuddy, 10 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Sweetheart, 5 * 60000);
            RimpsycheDatabase.RelationCullTick.Add(DefOfRPR.RPR_Date, 5 * 60000);

            RimpsycheDatabase.RelationMaxAgeTick.Add(DefOfRPR.RPR_Lovebuddy, 45 * 60000);
            RimpsycheDatabase.RelationMaxAgeTick.Add(DefOfRPR.RPR_Sweetheart, 10 * 60000);
            RimpsycheDatabase.RelationMaxAgeTick.Add(DefOfRPR.RPR_Date, 15 * 60000);

            //No relation: 0.1. Lover and above: 1.
            RimpsycheDatabase.RelationshipCeiling.Add(DefOfRPR.RPR_Lovebuddy, 0.2f);
            RimpsycheDatabase.RelationshipCeiling.Add(DefOfRPR.RPR_Sweetheart, 0.35f);
            RimpsycheDatabase.RelationshipCeiling.Add(DefOfRPR.RPR_Date, 0.6f);
            RimpsycheDatabase.RelationshipCeiling.Add(DefOfRPR.RPR_Lovefriend, 0.85f);

            RimpsycheDatabase.DateThoughtHash.Add(DefOfRPR.RPR_HadDate.shortHash);
            RimpsycheDatabase.WentNowhereThoughtDef = DefOfRPR.RPR_WentNowhere;
            RimpsycheDatabase.ShutDownThoughtDef = DefOfRPR.RPR_ShutDown_Initiator;
            RimpsycheDatabase.RomanceBlockThoughtHash.Add(DefOfRPR.RPR_WentNowhere.shortHash);
            RimpsycheDatabase.RomanceBlockThoughtHash.Add(DefOfRPR.RPR_ShutDown_Initiator.shortHash);
            RimpsycheDatabase.RebuffThoughtHash.Add(DefOfRPR.RPR_FlirtedFailed_Initiator.shortHash);
            RimpsycheDatabase.FlirtRebuffDecidingThoughtHash.Add(DefOfRPR.RPR_FlirtedFailed_Initiator.shortHash);
            RimpsycheDatabase.FlirtRebuffDecidingThoughtHash.Add(DefOfRPR.RPR_FlirtedWith_Initiator.shortHash);
            RimpsycheDatabase.FlirtRebuffDecidingThoughtHash.Add(DefOfRPR.RPR_FlirtedWith_Recipient.shortHash);

            RimpsycheDatabase.SelfLoggingInteractionDefs.Add(DefOfRPR.RPR_RomanticInteraction_StartFlirt);
            RimpsycheDatabase.SelfLoggingInteractionDefs.Add(DefOfRPR.RPR_RomanticInteraction_ShowAffection);
            RimpsycheDatabase.SelfLoggingInteractionDefs.Add(DefOfRPR.RPR_Interaction_StartHangout);
        }
    }

}
