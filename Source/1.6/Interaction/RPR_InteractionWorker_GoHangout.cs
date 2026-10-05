using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_InteractionWorker_GoHangout : InteractionWorker
    {
        public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            if (initPsyche.Enabled != true) return 0f;
            var reciPsyche = recipient.compPsyche();
            if (reciPsyche.Enabled != true) return 0f;

            if (initiator.lord?.LordJob as RPR_InteractionLord != null) return 0;
            if (recipient.lord?.LordJob as RPR_InteractionLord != null) return 0;
            if (RPR_InteractionUtility.HasValidRaincheck(initiator, initPsyche, recipient, reciPsyche))
            {
                //Raincheck should be covered by Flirt interaction.
                return 0f;
            }
            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient)) return 0f;
            //TODO: Opinion and personality should decide the selectionweight.
            return 0f;
        }
        public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks, out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
        {
            letterText = null;
            letterLabel = null;
            letterDef = null;
            lookTargets = null;
            var initPsyche = initiator.compPsyche();
            var reciPsyche = recipient.compPsyche();
            //TODO: acceptance chance
            var aceepted = true;
            if (!aceepted)
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipHangoutReject);
                return;
            }

            bool started = RPR_InteractionUtility.TryExecuteHangout(initiator, recipient, false)
                        || RPR_MingleTogether_HangoutWorker.TryStartMingle(initiator, recipient, false);

            if (started)
            {
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipHangoutAccept);
            }
            else if (PawnUtility.ShouldSendNotificationAbout(initiator) || PawnUtility.ShouldSendNotificationAbout(recipient))
            {
                Messages.Message("RPR_MingleFailed".Translate(initiator.Named("PAWN1"), recipient.Named("PAWN2")),
                    new LookTargets(initiator, recipient), MessageTypeDefOf.NeutralEvent, historical: false);
                extraSentencePacks.Add(DefOfRPR.Sentence_RimpsycheRelationshipHangoutNothingToDo);
            }
        }
    }
}
