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
                var lord = initiator.lord?.LordJob as RPR_HangoutLord;
                if (lord == null) return;
                if (lord.Initiator == initiator && lord.Recipient == recipient)
                {
                    lord.InitScore += initOpinionOffset;
                    lord.ReciScore += reciOpinionOffset;
                    lord.InitConvoCount += 1;
                }
                else if (lord.Initiator == recipient && lord.Recipient == initiator)
                {
                    lord.InitScore += reciOpinionOffset;
                    lord.ReciScore += initOpinionOffset;
                    lord.ReciConvoCount += 1;
                }
            }
        }
    }
}
