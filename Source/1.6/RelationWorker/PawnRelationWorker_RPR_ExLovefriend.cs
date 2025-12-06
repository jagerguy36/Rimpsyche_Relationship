using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class PawnRelationWorker_RPR_ExLovefriend : PawnRelationWorker
    {
        public override float GenerationChance(Pawn generated, Pawn other, PawnGenerationRequest request)
        {
            return LovePartnerRelationUtility.LovePartnerRelationGenerationChance(generated, other, request, ex: true) * BaseGenerationChanceFactor(generated, other, request);
        }

        public override void CreateRelation(Pawn generated, Pawn other, ref PawnGenerationRequest request)
        {
            generated.relations.AddDirectRelation(DefOfRPR.RPR_ExLovefriend, other);
        }
    }
}
