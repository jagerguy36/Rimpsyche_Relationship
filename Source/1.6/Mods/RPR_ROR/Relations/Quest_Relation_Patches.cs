using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //A Heart's Return breakup
    [HarmonyPatch(typeof(QuestUtils), nameof(QuestUtils.BreakUpWith))]
    public static class QuestUtils_BreakUpWith_Patch
    {
        public static void Prefix(Pawn initiator, Pawn recipient)
        {
            initiator.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovefriend, recipient);
        }
    }

    //Bond of Freedom breakup
    [HarmonyPatch(typeof(QuestPart_BondOfFreedom_Reject), "CheckShouldBreakup")]
    public static class QuestPart_BondOfFreedom_Reject_CheckShouldBreakup_Patch
    {
        public static void Postfix(bool __result, Pawn ___lover, Pawn ___slave)
        {
            if (!__result) return;
            ___lover.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovefriend, ___slave);
        }
    }

    //From the Ashes remarriage
    [HarmonyPatch(typeof(QuestUtils), nameof(QuestUtils.ReMarryWith))]
    public static class QuestUtils_ReMarryWith_Patch
    {
        public static void Postfix(Pawn pawn, Pawn other)
        {
            QuestCommitmentCleanup.EndCasualRelations(pawn, other);
        }
    }

    //Diplomatic Marriage engagement.
    [HarmonyPatch(typeof(Dialog_DiplomaticMarriage), "FinalizeBetrothedSelection")]
    public static class Dialog_DiplomaticMarriage_FinalizeBetrothedSelection_Patch
    {
        //Make room before the Fiance is added, like Promote.
        public static void Prefix(Pawn ___suitor, Pawn ___betrothed)
        {
            RPR_Utility.BreakCommittedRelationsForNewPartner(___suitor, out List<Pawn> exesA);
            RPR_Utility.BreakCommittedRelationsForNewPartner(___betrothed, out List<Pawn> exesB);
            for (int i = 0; i < exesA.Count; i++)
            {
                if (exesA[i].Dead) continue;
                exesA[i].needs?.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.BrokeUpWithMe, ___suitor);
                Messages.Message("LetterNoLongerLovers".Translate(___suitor.LabelShort, exesA[i].LabelShort, ___suitor.Named("PAWN1"), exesA[i].Named("PAWN2")), ___suitor, MessageTypeDefOf.NeutralEvent);
            }
            for (int i = 0; i < exesB.Count; i++)
            {
                if (exesB[i].Dead) continue;
                exesB[i].needs?.mood?.thoughts.memories.TryGainMemory(ThoughtDefOf.BrokeUpWithMe, ___betrothed);
                Messages.Message("LetterNoLongerLovers".Translate(___betrothed.LabelShort, exesB[i].LabelShort, ___betrothed.Named("PAWN1"), exesB[i].Named("PAWN2")), ___betrothed, MessageTypeDefOf.NeutralEvent);
            }
        }
        public static void Postfix(Pawn ___suitor, Pawn ___betrothed)
        {
            QuestCommitmentCleanup.EndCasualRelations(___suitor, ___betrothed);
        }
    }

    //For quests that add a committed relation directly.
    public static class QuestCommitmentCleanup
    {
        public static void EndCasualRelations(Pawn a, Pawn b)
        {
            a.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Lovebuddy, b);
            a.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Sweetheart, b);
            a.relations.TryRemoveDirectRelation(DefOfRPR.RPR_Date, b);
            RPR_Utility.TryCullCasualRelations(a, out List<Pawn> culledA);
            RPR_Utility.TryCullCasualRelations(b, out List<Pawn> culledB);
            for (int i = 0; i < culledA.Count; i++)
            {
                if (culledA[i].Dead) continue;
                Messages.Message("RPR_LetterEndedCasual".Translate(a.Named("PAWN1"), culledA[i].Named("PAWN2")), a, MessageTypeDefOf.NeutralEvent);
            }
            for (int i = 0; i < culledB.Count; i++)
            {
                if (culledB[i].Dead) continue;
                Messages.Message("RPR_LetterEndedCasual".Translate(b.Named("PAWN1"), culledB[i].Named("PAWN2")), b, MessageTypeDefOf.NeutralEvent);
            }
        }
    }
}
