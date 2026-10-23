using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Hookup_Necking : RPR_HookupDriver
    {
        protected override IEnumerable<Toil> MakeActivityToils()
        {
            yield return MakeGatherToil(LocationCell, false);
            yield return MakeMillAroundToil(LocationCell);
            yield return Toils_Goto.GotoCell(LocationCell, PathEndMode.OnCell);
            yield return MakeGetReadyAndWaitToil(IntVec3.Invalid);
            Toil lovin = ToilMaker.MakeToil("Lovin");
            lovin.defaultCompleteMode = ToilCompleteMode.Never;
            lovin.tickIntervalAction = delegate (int delta)
            {
                if (pawn.IsHashIntervalTick(100, delta))
                {
                    FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.Heart);
                }
                pawn.GainComfortFromCellIfPossible(delta);
            };
            AddLovinToilOutcome(lovin, PartnerInd);
            lovin.socialMode = RandomSocialMode.Off;
            yield return lovin;
        }
        public override void GiveMemory(Pawn pawn, Pawn partner)
        {
            Log.Message("GiveMemory called by neckin");
            Thought_Memory thought_Memory = (Thought_Memory)ThoughtMaker.MakeThought(ThoughtDefOf.GotSomeLovin);
            if ((pawn.health != null && pawn.health.hediffSet != null && pawn.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)) || (Partner.health != null && Partner.health.hediffSet != null && Partner.health.hediffSet.hediffs.Any((Hediff h) => h.def == HediffDefOf.LoveEnhancer)))
            {
                thought_Memory.moodPowerFactor = 0.75f;
            }
            else
            {
                thought_Memory.moodPowerFactor = 0.5f;
            }
            pawn.needs.mood?.thoughts.memories.TryGainMemory(thought_Memory, Partner);
            //Each pawn's driver adds its own side of the relationship. Half of full lovin, like the mood.
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled == true && partner.compPsyche()?.Enabled == true)
                pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.005f);
        }
    }

}

