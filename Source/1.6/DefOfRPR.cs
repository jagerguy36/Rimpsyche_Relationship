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

        public static InteractionDef RPR_DevolopCrush;
        public static InteractionDef RPR_RomanticInteraction_StartFlirt;
        public static InteractionDef RPR_RomanticInteraction_SweetFlirt;
        public static InteractionDef RPR_RomanticInteraction_SteamyFlirt;
        public static InteractionDef RPR_RomanticInteraction_Raincheck;
        public static InteractionDef RPR_MakeOfficial;

        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedGood;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedBad;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedSweetheart;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedHangout;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedHangoutLater;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedHookup;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedHookupLater;
        public static RulePackDef Sentence_RimpsycheRelationshipFlirtedFizzled;
        public static RulePackDef Sentence_RimpsycheRelationshipMoveInAccepted;
        public static RulePackDef Sentence_RimpsycheRelationshipMoveInDeclined;
        public static RulePackDef Sentence_RimpsycheRelationshipHangoutAccept;
        public static RulePackDef Sentence_RimpsycheRelationshipHangoutReject;
        public static RulePackDef Sentence_RimpsycheRelationshipHangoutNothingToDo;

        public static ThoughtDef RPR_Smitten;
        public static ThoughtDef RPR_FlirtedWith_Initiator;
        public static ThoughtDef RPR_FlirtedWith_Recipient;
        public static ThoughtDef RPR_FlirtedFailed_Initiator;
        public static ThoughtDef RPR_FlirtedFailed_Recipient;
        public static ThoughtDef RPR_FlirtedFailed_RecipientMood;
        public static ThoughtDef RPR_HadHangout;
        public static ThoughtDef RPR_DateChoseSomeoneElse;
        public static ThoughtDef RPR_MoveInDeclined;

        public static RPR_HangoutDef RPR_SeatedDateHangout;
        public static RPR_HangoutDef RPR_JoyDateHangout;
        public static RPR_HangoutDef RPR_MingleHangout;
        public static RPR_MakeoutDef RPR_Hookup;

        public static DutyDef RPR_InteractionDuty;

        public static JobDef RPR_JoinInBed;
        public static JobDef RPR_JoinInBedLovin;

        //SeatedDate
        public static JobDef RPR_DineTogether;
        public static JobDef RPR_DrinkTogether;
        public static JobDef RPR_RelaxTogether;
        //JoyDate
        public static JobDef RPR_GameOfUrTogether;
        public static JobDef RPR_ChessTogether;
        public static JobDef RPR_BilliardsTogether;

        public static JobDef RPR_MingleTogether;

        //Hookup
        public static JobDef RPR_Necking; //Quicke without nudity
        public static JobDef RPR_Quickie; //Quicke
        public static JobDef RPR_BedLovin; //In Bed

        //Vanila Defs
        public static TraitDef Gourmand;
        public static JoyGiverDef Play_Chess;
        public static JoyGiverDef Play_GameOfUr;
        public static JoyGiverDef Play_Billiards;

        public static InteractionDef Breakup;

        static DefOfRPR()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DefOfRPR));
        }
    }
}
