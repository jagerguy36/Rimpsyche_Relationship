using RimWorld;
using System.Text;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_DescriptorUtility
    {
        public static bool RomanceDescriptorApplies(CompPsyche compPsyche)
        {
            if (Rimpsyche.SexualityModuleLoaded) return compPsyche.Sexuality.SexualityExpressed();
            var pawn = compPsyche.parentPawn;
            return !pawn.DevelopmentalStage.Juvenile() && !pawn.Inhumanized();
        }
    }
    public class SweetSteamyDescriptorWorker : PsycheDescriptorWorker
    {
        protected override float Score(CompPsyche compPsyche)
        {
            if (!RPR_DescriptorUtility.RomanceDescriptorApplies(compPsyche))
                return 0f;
            float sweetFactor = compPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.5~1.5
            float steamyFactor = compPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.35~1.95
            if (sweetFactor > steamyFactor)
                return 0.3043f * (sweetFactor / steamyFactor - 1f); //0~1
            return 0.3448f * (1f - steamyFactor / sweetFactor); //-1~0
        }
        protected override void Evaluate(StringBuilder ctx, CompPsyche compPsyche, float score)
        {
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Loyalty);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Authenticity);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Propriety);
            if (compPsyche.Personality.GetPersonality(PersonalityDefOf.Rimpsyche_Compassion) < 0f)
                Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Compassion);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Playfulness, PsycheDescDirection.Negative);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Passion, PsycheDescDirection.Negative);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Confidence, PsycheDescDirection.Negative);
        }
    }
    //Replaces Sexuality's MarriageProne
    public class CommitmentDescriptorWorker : PsycheDescriptorWorker
    {
        protected override float Score(CompPsyche compPsyche)
        {
            if (!RPR_DescriptorUtility.RomanceDescriptorApplies(compPsyche))
                return 0f;
            float loyalty = compPsyche.Personality.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty);
            float passion = compPsyche.Personality.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
            float loveC = loyalty * (3f + passion) / 4f; // -1 ~ 1
            float social = compPsyche.Personality.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability); // -1 ~ 1
            return (5f * loveC + social) / 6f;
        }
        protected override void Evaluate(StringBuilder ctx, CompPsyche compPsyche, float score)
        {
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Loyalty);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Passion);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Sociability);
        }
    }
    public class RecoveryDescriptorWorker : PsycheDescriptorWorker
    {
        protected override float Score(CompPsyche compPsyche)
        {
            if (!RPR_DescriptorUtility.RomanceDescriptorApplies(compPsyche))
                return 0f;
            float tolerance = compPsyche.Evaluate(RimpsycheDatabase.RebuffTolerance); //0~[0.3]~0.6
            return (tolerance - 0.3f) / 0.3f; //-1~1
        }
        protected override void Evaluate(StringBuilder ctx, CompPsyche compPsyche, float score)
        {
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Confidence);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Passion);
        }
    }
    public class HookupDescriptorWorker : PsycheDescriptorWorker
    {
        protected override float Score(CompPsyche compPsyche)
        {
            if (!RPR_DescriptorUtility.RomanceDescriptorApplies(compPsyche))
                return 0f;
            float modestyFactor = compPsyche.Evaluate(RelationshipFormula.RPR_HookupModestyFactor); //0.75~1
            return 4f * (modestyFactor - 1f); //-1~0
        }
        protected override void Evaluate(StringBuilder ctx, CompPsyche compPsyche, float score)
        {
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Propriety, PsycheDescDirection.Negative);
            Blame(ctx, compPsyche, PersonalityDefOf.Rimpsyche_Openness);
        }
    }
}
