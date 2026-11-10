using HarmonyLib;
using RomanceOnTheRim;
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
}
