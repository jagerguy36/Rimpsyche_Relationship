using HarmonyLib;
using RimWorld;
using RomanceOnTheRim;
using Verse;

namespace Maux36.RimPsyche.Relationship.ROR
{
    //common kiss == affectionate moment
    [HarmonyPatch(typeof(KissUtility), nameof(KissUtility.GetThoughtDefForKissType))]
    public static class KissUtility_GetThoughtDefForKissType_Patch
    {
        public static void Postfix(ref ThoughtDef __result, KissUtility.KissType kissType)
        {
            if (kissType == KissUtility.KissType.Common)
                __result = DefOfRPR.RPR_AffectionateMoment;
        }
    }

    //Kisses and pillow talk count as romantic interactions(Show Affection)
    [HarmonyPatch(typeof(LordJob_RomanticInteraction), nameof(LordJob_RomanticInteraction.Notify_Interacted))]
    public static class LordJob_RomanticInteraction_Notify_Interacted_Patch
    {
        public static void Postfix(LordJob_RomanticInteraction __instance)
        {
            if (__instance is LordJob_Kiss || __instance is LordJob_PillowTalk)
            {
                var initPsyche = __instance.Initiator.compPsyche();
                var reciPsyche = __instance.Recipient.compPsyche();
                if (initPsyche?.Enabled == true) initPsyche.Relationship.RegisterRomanceInteraction(__instance.Recipient);
                if (reciPsyche?.Enabled == true) reciPsyche.Relationship.RegisterRomanceInteraction(__instance.Initiator);
                return;
            }
            RPR_InteractionUtility.NotifyDate(__instance.Initiator, __instance.Recipient);
        }
    }
}
