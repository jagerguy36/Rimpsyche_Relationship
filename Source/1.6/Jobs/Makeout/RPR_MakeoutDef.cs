using RimWorld;
using System;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_MakeoutDef : Def
    {
        public Type workerClass = typeof(RPR_MakeoutWorker);

        [NoTranslate]
        public readonly string symbol;

        public TaleDef taleDef;

        public RulePack logRulesInitiator;

        public RulePack logRulesRecipient;

        [Unsaved(false)]
        private RPR_MakeoutWorker workerInt;
        public RPR_MakeoutWorker Worker
        {
            get
            {
                if (workerInt == null)
                {
                    workerInt = (RPR_MakeoutWorker)Activator.CreateInstance(workerClass);
                    workerInt.makeoutDef = this;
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