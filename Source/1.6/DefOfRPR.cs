using RimWorld;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [DefOf]
    public static class DefOfRPR
    {
        public static PawnRelationDef RPR_Lovebuddy;
        public static PawnRelationDef RPR_Sweetheart;
        public static PawnRelationDef RPR_Date;
        public static PawnRelationDef RPR_Lovefriend;
        public static PawnRelationDef RPR_ExLovefriend;

        public static InteractionDef RPR_RomanticInteraction_StartFlirt;
        public static InteractionDef RPR_RomanticInteraction_Flirt;

        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedGood;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedBad;

        public static ThoughtDef RPR_Smitten;
        public static ThoughtDef RPR_FlirtedWith;

        public static RPR_HangoutDef RPR_HSocializeTogether;

        public static DutyDef RPR_DateDuty;

        public static JobDef RPR_DateWander;
        public static JobDef RPR_DateSeated;

        static DefOfRPR()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DefOfRPR));
        }
    }
}
