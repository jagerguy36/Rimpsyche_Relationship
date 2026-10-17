using HarmonyLib;
using Verse;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class ConversationHook
    {
        [HarmonyPatch(typeof(InteractionWorker_StartConversation), "InteractionHook")]
        public class Patch_InteractionWorker_StartConversation_Hook
        {
            //InteractionHook(Pawn initiator, Pawn recipient, Topic convoTopic, float alignment, float initOpinionOffset, float reciOpinionOffset)
            public static void Postfix(Pawn initiator, Pawn recipient, float initOpinionOffset, float reciOpinionOffset)
            {
                if (initiator.jobs.curDriver is not RPR_HangoutDriver initDriver) return;
                if (initDriver.Partner != recipient) return;
                if (recipient.jobs.curDriver is not RPR_HangoutDriver reciDriver) return;
                if (reciDriver.Partner != initiator) return;
                initDriver.score += initOpinionOffset;
                reciDriver.score += reciOpinionOffset;
                initDriver.convoCount += 1;
            }
        }
    }
}
