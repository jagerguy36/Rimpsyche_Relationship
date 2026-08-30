using RimWorld;
using System;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HangoutDef : Def
    {
        public Type workerClass = typeof(RPR_HangoutWorker);

        [NoTranslate]
        private string symbol;

        public TaleDef taleDef;

        public RulePack logRulesInitiator;

        public RulePack logRulesRecipient;

        [Unsaved(false)]
        private RPR_HangoutWorker workerInt;
        public RPR_HangoutWorker Worker
        {
            get
            {
                if (workerInt == null)
                {
                    workerInt = (RPR_HangoutWorker)Activator.CreateInstance(workerClass);
                    workerInt.hangoutDef = this;
                }
                return workerInt;
            }
        }
        [Unsaved(false)]
        private Texture2D symbolTex;
        public Texture2D Symbol
        {
            get
            {
                if (symbolTex == null)
                {
                    symbolTex = ContentFinder<Texture2D>.Get(symbol);
                }
                return symbolTex;
            }
        }
    }
}