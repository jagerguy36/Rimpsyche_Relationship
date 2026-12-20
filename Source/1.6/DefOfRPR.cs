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

        [MayRequireIdeology]
        public static PreceptDef Lovin_FreeApproved;

        public static InteractionDef RPR_RomanticInteraction_DevelopCrush;
        public static InteractionDef RPR_RomanticInteraction_Glance;
        public static InteractionDef RPR_Interaction_FriendlyMoment;
        public static InteractionDef RPR_RomanticInteraction_StartFlirt;
        public static InteractionDef RPR_RomanticInteraction_SweetFlirt;
        public static InteractionDef RPR_RomanticInteraction_SteamyFlirt;
        public static InteractionDef RPR_RomanticInteraction_Raincheck;
        public static InteractionDef RPR_RomanticInteraction_HangoutRaincheck;
        public static InteractionDef RPR_RomanticInteraction_PsychicLovers;
        public static InteractionDef RPR_RomanticInteraction_MakeOfficial;
        public static InteractionDef RPR_RomanticInteraction_AskToMoveIn;
        public static InteractionDef RPR_RomanticInteraction_BecameLovebuddies;
        public static InteractionDef RPR_RomanticInteraction_StartedDatingAfterHookup;
        public static InteractionDef RPR_RomanticInteraction_ShowAffection;
        public static InteractionDef RPR_RomanticInteraction_Affection;
        public static InteractionDef RPR_RomanticInteraction_AffectionStrained;
        public static InteractionDef RPR_RomanticInteraction_AffectionHookup;
        public static InteractionDef RPR_RomanticInteraction_AffectionDate;
        public static InteractionDef RPR_Interaction_StartHangout;
        public static InteractionDef RPR_Interaction_Hangout;

        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedGood;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedBad;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedShutdown;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedSweetheart;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedStartedDating;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedDate;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedDateLater;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedHangout;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedHangoutLater;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedHookup;
        public static RulePackDef Sentence_RimpsycheRelationship_FlirtedFizzled;
        public static RulePackDef Sentence_RimpsycheRelationship_MakeOfficialAccepted;
        public static RulePackDef Sentence_RimpsycheRelationship_MoveInAccepted;
        public static RulePackDef Sentence_RimpsycheRelationship_MoveInDeclined;
        public static RulePackDef Sentence_RimpsycheRelationship_DateReaction;
        public static RulePackDef Sentence_RimpsycheRelationship_DateReactionTogether;
        public static RulePackDef Sentence_RimpsycheRelationship_SweetReaction;
        public static RulePackDef Sentence_RimpsycheRelationship_SweetReactionTogether;
        public static RulePackDef Sentence_RimpsycheRelationship_CoupleReaction;
        public static RulePackDef Sentence_RimpsycheRelationship_CoupleReactionTogether;
        public static RulePackDef Sentence_RimpsycheRelationship_CalledOffInitiator;
        public static RulePackDef Sentence_RimpsycheRelationship_CalledOffRecipient;
        public static RulePackDef Sentence_RimpsycheRelationship_StayFriendsInitiator;
        public static RulePackDef Sentence_RimpsycheRelationship_StayFriendsRecipient;
        public static RulePackDef Sentence_RimpsycheRelationship_SweetheartEndedInitiator;
        public static RulePackDef Sentence_RimpsycheRelationship_SweetheartEndedRecipient;
        public static RulePackDef Sentence_RimpsycheRelationship_BecameSweethearts;
        public static RulePackDef Sentence_RimpsycheRelationship_StartedDating;
        public static RulePackDef Sentence_RimpsycheRelationship_CutShort;
        public static RulePackDef Sentence_RimpsycheRelationship_FriendlyReaction;
        public static RulePackDef Sentence_RimpsycheRelationship_FriendlyReactionTogether;
        public static RulePackDef Sentence_RimpsycheRelationship_HangoutAccept;
        public static RulePackDef Sentence_RimpsycheRelationship_HangoutReject;
        public static RulePackDef Sentence_RimpsycheRelationship_HangoutNothingToDo;

        public static ThoughtDef RPR_Smitten;
        public static ThoughtDef RPR_FlirtedWith_Initiator;
        public static ThoughtDef RPR_CaughtMyEye;
        public static ThoughtDef RPR_FriendlyMoment;
        public static ThoughtDef RPR_FlirtedWith_Recipient;
        public static ThoughtDef RPR_FlirtedFailed_Initiator;
        public static ThoughtDef RPR_FlirtedFailed_Recipient;
        public static ThoughtDef RPR_FlirtedFailed_RecipientMood;
        public static ThoughtDef RPR_ShutDown_Initiator;
        public static ThoughtDef RPR_ShutDown_Recipient;
        public static ThoughtDef RPR_HadHangout;
        public static ThoughtDef RPR_HadHangoutMood;
        public static ThoughtDef RPR_HadDate;
        public static ThoughtDef RPR_HadDateMood;
        public static ThoughtDef RPR_DateChoseSomeoneElse;
        public static ThoughtDef RPR_MoveInDeclined;
        public static ThoughtDef RPR_WentNowhere;
        public static ThoughtDef RPR_AffectionateMoment;

        public static RPR_HangoutDef RPR_SeatedDateHangout;
        public static RPR_HangoutDef RPR_JoyDateHangout;
        public static RPR_HangoutDef RPR_MingleHangout;
        public static RPR_HookupDef RPR_LovinHookup;

        public static JobDef RPR_JoinInBed;
        public static JobDef RPR_JoinInBedLovin;
        public static JobDef RPR_JoinInBedEntry;
        public static JobDef RPR_AwaitPawn;

        //SeatedDate
        public static JobDef RPR_DineTogether;
        public static JobDef RPR_DrinkTogether;
        public static JobDef RPR_RelaxTogether;
        //JoyDate
        public static JobDef RPR_HoopstoneTogether;
        public static JobDef RPR_HorseshoesTogether;
        public static JobDef RPR_GameOfUrTogether;
        public static JobDef RPR_ChessTogether;
        public static JobDef RPR_PokerTogether;
        public static JobDef RPR_BilliardsTogether;
        public static JobDef RPR_SkygazeTogether;
        public static JobDef RPR_WatchTelevisionTogether;

        public static JobDef RPR_MingleTogether;

        //Hookup
        public static JobDef RPR_Necking; //Quicke without nudity
        public static JobDef RPR_Quickie; //Quicke
        public static JobDef RPR_BedLovin; //In Bed

        //Vanila Defs
        public static ThoughtDef Affair;
        public static TraitDef Gourmand;
        public static JoyGiverDef Play_Hoopstone;
        public static JoyGiverDef Play_Horseshoes;
        public static JoyGiverDef Play_GameOfUr;
        public static JoyGiverDef Play_Billiards;
        public static JoyGiverDef Skygaze;
        public static JoyGiverDef WatchTelevision;

        public static InteractionDef Breakup;

        static DefOfRPR()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(DefOfRPR));
        }
    }
}
