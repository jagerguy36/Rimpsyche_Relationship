using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Maux36.RimPsyche.Relationship
{
    public class LogEntry_RPR_MakeoutLog : LogEntry
    {
        private RPR_MakeoutDef makeoutDef;

        public Pawn Initiator;

        public Pawn Recipient;

        private string activityName;

        private bool isRomantic = false;

        protected List<RulePackDef> extraSentencePacks;
        protected string InitiatorName
        {
            get
            {
                if (Initiator == null)
                {
                    return "null";
                }
                return Initiator.LabelShort;
            }
        }

        private string RecipientName
        {
            get
            {
                if (Recipient == null)
                {
                    return "null";
                }
                return Recipient.LabelShort;
            }
        }

        public LogEntry_RPR_MakeoutLog()
        {
        }
        public LogEntry_RPR_MakeoutLog(RPR_MakeoutDef def, Pawn initiator, Pawn recipient)
        {
            makeoutDef = def;
            Initiator = initiator;
            Recipient = recipient;
        }
        public LogEntry_RPR_MakeoutLog(RPR_MakeoutDef def, Pawn initiator, Pawn recipient, string logNameOverride, bool isRomantic, List<RulePackDef> extraSentencePacks = null)
        {
            Log.Message($"log entry created with : logNameOverride={logNameOverride}, isRomantic={isRomantic}");
            makeoutDef = def;
            Initiator = initiator;
            Recipient = recipient;
            activityName = logNameOverride;
            this.isRomantic = isRomantic;
            this.extraSentencePacks = extraSentencePacks;
        }

        public override bool Concerns(Thing t)
        {
            if (t != Initiator)
            {
                return t == Recipient;
            }
            return true;
        }

        public override IEnumerable<Thing> GetConcerns()
        {
            if (Initiator != null)
            {
                yield return Initiator;
            }
            if (Recipient != null)
            {
                yield return Recipient;
            }
        }

        public override bool CanBeClickedFromPOV(Thing pov)
        {
            if (pov != Recipient || !CameraJumper.CanJump(Initiator))
            {
                if (pov == Initiator)
                {
                    return CameraJumper.CanJump(Recipient);
                }
                return false;
            }
            return true;
        }

        public override void ClickedFromPOV(Thing pov)
        {
            if (pov == Initiator)
            {
                CameraJumper.TryJumpAndSelect(Recipient);
                return;
            }
            else if (pov == Recipient)
            {
                CameraJumper.TryJumpAndSelect(Initiator);
                return;
            }
            throw new NotImplementedException();
        }
        public override Texture2D IconFromPOV(Thing pov)
        {
            return makeoutDef.Symbol;
        }

        public override string GetTipString()
        {
            return makeoutDef.LabelCap + "\n" + base.GetTipString();
        }


        protected override string ToGameStringFromPOV_Worker(Thing pov, bool forceLog)
        {
            if (Initiator == null || Recipient == null)
            {
                Log.ErrorOnce("LogEntry_RPR_MakeoutLog has a null pawn reference.", 34422);
                return "[" + makeoutDef.label + " error: null pawn reference]";
            }
            Rand.PushState();
            Rand.Seed = logID;
            GrammarRequest request = base.GenerateGrammarRequest();
            request.Constants.Add("ACTIVITY", activityName ?? "default");
            request.Constants.Add("ROMANTIC", isRomantic ? "true" : "false");
            string text;
            if (pov == Initiator)
            {
                request.IncludesBare.Add(makeoutDef.logRulesInitiator);
                request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", Initiator, request.Constants));
                request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", Recipient, request.Constants));
                text = GrammarResolver.Resolve("r_interaction", request, "interaction from initiator", forceLog);
            }
            else if (pov == Recipient)
            {
                if (makeoutDef.logRulesRecipient != null)
                {
                    request.IncludesBare.Add(makeoutDef.logRulesRecipient);
                }
                else
                {
                    request.IncludesBare.Add(makeoutDef.logRulesInitiator);
                }
                request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", Initiator, request.Constants));
                request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", Recipient, request.Constants));
                text = GrammarResolver.Resolve("r_interaction", request, "interaction from recipient", forceLog);
            }
            else
            {
                Log.ErrorOnce("Cannot display LogEntry_RPR_MakeoutLog from POV who isn't initiator or recipient.", 51251);
                text = ToString();
            }
            if (extraSentencePacks != null)
            {
                for (int i = 0; i < extraSentencePacks.Count; i++)
                {
                    request.Clear();
                    request.Includes.Add(extraSentencePacks[i]);
                    request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", Initiator, request.Constants));
                    request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", Recipient, request.Constants));
                    text = text + " " + GrammarResolver.Resolve(extraSentencePacks[i].FirstRuleKeyword, request, "extraSentencePack", forceLog, extraSentencePacks[i].FirstUntranslatedRuleKeyword);
                }
            }
            Rand.PopState();
            return text;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref makeoutDef, "makeoutDef");
            Scribe_References.Look(ref Initiator, "initiator", saveDestroyedThings: true);
            Scribe_References.Look(ref Recipient, "recipient", saveDestroyedThings: true);
            Scribe_Values.Look(ref isRomantic, "isRomantic", false);
            Scribe_Values.Look(ref activityName, "activityName", null);
            Scribe_Collections.Look(ref extraSentencePacks, "extras", LookMode.Undefined);
        }
        public override string ToString()
        {
            return makeoutDef.label + ": " + InitiatorName + "->" + RecipientName;
        }
    }

}
