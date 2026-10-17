using RimWorld;
using System;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_HookupDef : Def
    {
        public Type workerClass = typeof(RPR_HookupWorker);

        [NoTranslate]
        public readonly string symbol;

        public TaleDef taleDef;

        public RulePack logRulesInitiator;

        public RulePack logRulesRecipient;

        [Unsaved(false)]
        private RPR_HookupWorker workerInt;
        public RPR_HookupWorker Worker
        {
            get
            {
                if (workerInt == null)
                {
                    workerInt = (RPR_HookupWorker)Activator.CreateInstance(workerClass);
                    workerInt.hookupDef = this;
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