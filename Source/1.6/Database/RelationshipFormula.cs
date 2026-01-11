
using UnityEngine;

namespace Maux36.RimPsyche.Relationship
{
    public class RelationshipFormula
    {
        public static RimpsycheFormula sweetFactor = new(
            "sweetFactor",
            (tracker) =>
            {
                float loyalty = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty);
                float authenticity = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Authenticity);
                float negSeriousness = Mathf.Min(tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness), 0f);
                float negColdheartedness = Mathf.Min(tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Compassion), 0f);
                return 1f + loyalty * 0.15f + authenticity * 0.05f - 0.05f * negSeriousness + 0.05f * negColdheartedness; //0.75~1.25
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
    }
}
