using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Maux36.RimPsyche.Relationship
{
    public class LogEntry_RPR_HangoutLog : LogEntry
    {
        private RPR_HangoutDef hangoutDef;

        public Pawn Initiator;

        public Pawn Recipient;

        private string activityName;

        private HangoutKind hangoutKind;

        private int initStage = -1;
        private int reciStage = -1;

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

        public LogEntry_RPR_HangoutLog()
        {
        }
        public LogEntry_RPR_HangoutLog(RPR_HangoutDef def, Pawn initiator, Pawn recipient)
        {
            hangoutDef = def;
            Initiator = initiator;
            Recipient = recipient;
        }
        public LogEntry_RPR_HangoutLog(RPR_HangoutDef def, Pawn initiator, Pawn recipient, string logNameOverride, HangoutKind hangoutKind, int initStage, int reciStage, List<RulePackDef> extraSentencePacks = null)
        {
            Log.Message($"log entry created with : logNameOverride={logNameOverride}, hangoutKind={hangoutKind}");
            hangoutDef = def;
            Initiator = initiator;
            Recipient = recipient;
            activityName = logNameOverride;
            this.hangoutKind = hangoutKind;
            this.initStage = initStage;
            this.reciStage = reciStage;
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
            if (hangoutKind == HangoutKind.Date)
                return hangoutDef.RomSymbol;
            else
                return hangoutDef.Symbol;
        }

        public override string GetTipString()
        {
            TaggedString label = hangoutKind == HangoutKind.Date ? "RPR_DateLabel".Translate().CapitalizeFirst() : hangoutDef.LabelCap;
            return label + "\n" + base.GetTipString();
        }


        protected override string ToGameStringFromPOV_Worker(Thing pov, bool forceLog)
        {
            if (Initiator == null || Recipient == null)
            {
                Log.ErrorOnce("LogEntry_RPR_HangoutLog has a null pawn reference.", 34422);
                return "[" + hangoutDef.label + " error: null pawn reference]";
            }
            Rand.PushState();
            Rand.Seed = logID;
            GrammarRequest request = base.GenerateGrammarRequest();
            request.Constants.Add("ACTIVITY", activityName ?? "default");
            request.Constants.Add("KIND", hangoutKind.ToString());
            int povStage = pov == Recipient ? reciStage : initStage;
            string text;
            if (pov == Initiator)
            {
                request.IncludesBare.Add(hangoutDef.logRulesInitiator);
                request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", Initiator, request.Constants));
                request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", Recipient, request.Constants));
                text = GrammarResolver.Resolve("r_interaction", request, "interaction from initiator", forceLog);
            }
            else if (pov == Recipient)
            {
                if (hangoutDef.logRulesRecipient != null)
                {
                    request.IncludesBare.Add(hangoutDef.logRulesRecipient);
                }
                else
                {
                    request.IncludesBare.Add(hangoutDef.logRulesInitiator);
                }
                request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", Initiator, request.Constants));
                request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", Recipient, request.Constants));
                text = GrammarResolver.Resolve("r_interaction", request, "interaction from recipient", forceLog);
            }
            else
            {
                Log.ErrorOnce("Cannot display LogEntry_RPR_HangoutLog from POV who isn't initiator or recipient.", 51251);
                text = ToString();
            }
            if (extraSentencePacks != null)
            {
                for (int i = 0; i < extraSentencePacks.Count; i++)
                {
                    request.Clear();
                    request.Includes.Add(extraSentencePacks[i]);
                    request.Constants.Add("STAGE", povStage.ToString());
                    request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", Initiator, request.Constants));
                    request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", Recipient, request.Constants));
                    request.Rules.AddRange(GrammarUtility.RulesForPawn("SELF", pov == Recipient ? Recipient : Initiator, request.Constants));
                    request.Rules.AddRange(GrammarUtility.RulesForPawn("OTHER", pov == Recipient ? Initiator : Recipient, request.Constants));
                    text = text + " " + GrammarResolver.Resolve(extraSentencePacks[i].FirstRuleKeyword, request, "extraSentencePack", forceLog, extraSentencePacks[i].FirstUntranslatedRuleKeyword);
                }
            }
            Rand.PopState();
            return text;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref hangoutDef, "hangoutDef");
            Scribe_References.Look(ref Initiator, "initiator", saveDestroyedThings: true);
            Scribe_References.Look(ref Recipient, "recipient", saveDestroyedThings: true);
            Scribe_Values.Look(ref hangoutKind, "hangoutKind", HangoutKind.Friendly);
            Scribe_Values.Look(ref activityName, "activityName", null);
            Scribe_Values.Look(ref initStage, "initStage", -1);
            Scribe_Values.Look(ref reciStage, "reciStage", -1);
            Scribe_Collections.Look(ref extraSentencePacks, "extras", LookMode.Undefined);
        }
        public override string ToString()
        {
            return hangoutDef.label + ": " + InitiatorName + "->" + RecipientName;
        }
    }

}
