using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public abstract class RPR_MakeoutLord : RPR_InteractionLord
    {
        protected virtual RPR_MakeoutDef MakeoutDef => null;
        public TaleDef TaleDef => MakeoutDef?.taleDef;
        public bool drawNude = false;
        public bool isExplicit = false;
        protected RPR_MakeoutLord() : base() { }
        protected RPR_MakeoutLord(Pawn initiator, Pawn recipient) : base(initiator, recipient) { }
        protected override void RecordInteraction(List<RulePackDef> extraSentencePacks = null)
        {
            if (TaleDef != null)
            {
                TaleRecorder.RecordTale(TaleDef, Initiator, Recipient);
            }
            if (MakeoutDef != null)
            {
                Log.Message($"Logging makeout with override: {logNameOverride}");
                LogEntry_RPR_MakeoutLog entry = new LogEntry_RPR_MakeoutLog(MakeoutDef, Initiator, Recipient, logNameOverride, isRomantic, extraSentencePacks);
                Find.PlayLog.Add(entry);
            }
        }
    }
}
