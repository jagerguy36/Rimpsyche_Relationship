using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class PawnRelationWorker_RPR_Lovefriend : PawnRelationWorker
    {
        public override float GenerationChance(Pawn generated, Pawn other, PawnGenerationRequest request)
        {
            return LovePartnerRelationUtility.LovePartnerRelationGenerationChance(generated, other, request, ex: false) * BaseGenerationChanceFactor(generated, other, request);
        }

        public override void CreateRelation(Pawn generated, Pawn other, ref PawnGenerationRequest request)
        {
            generated.relations.AddDirectRelation(DefOfRPR.RPR_Lovefriend, other);
        }
    }
}
