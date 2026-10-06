
using UnityEngine;

namespace Maux36.RimPsyche.Relationship
{
    public class RelationshipFormula
    {
        public static RimpsycheFormula RPR_sweetFactor = new(
            "RPR_sweetFactor",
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
        public static RimpsycheFormula RPR_SteamyFactor = new(
            "RPR_SteamyFactor",
            (tracker) =>
            {
                float propriety = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
                float playfulness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion); //-1~1
                float confidence = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1

                float liberalFactor = 1f - 0.2f * propriety + 0.05f * playfulness; //0.75~1.25
                float forwardnessFactor = 1f + 0.05f * passion + 0.1f * confidence; //0.85~1.15
                return liberalFactor * forwardnessFactor;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_LiberalFactor = new(
            "RPR_LiberalFactor",
            (tracker) =>
            {
                float propriety = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
                float playfulness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness); //-1~1
                return 1f - 0.2f * propriety + 0.05f * playfulness; //0.75~1.25
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_ForwardnessFactor = new(
            "RPR_ForwardnessFactor",
            (tracker) =>
            {
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion); //-1~1
                float confidence = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence); //-1~1
                return 1f + 0.05f * passion + 0.1f * confidence; //0.85~1.15
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_HangoutChatFactor = new(
            "RPR_HangoutChatFactor",
            (tracker) =>
            {
                float sociability = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability); //-1~1
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion); //-1~1
                float talkativeness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Talkativeness); //-1~1
                return 1f - 0.35f * sociability - 0.1f * passion - 0.15f * talkativeness;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        //TODO: Formula work
        public static RimpsycheFormula RPR_HangoutLowbound = new(
            "RPR_HangoutLowbound",
            (tracker) =>
            {
                return 0.3f;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_FriendlyHangoutFactor = new(
            "RPR_FriendlyHangoutFactor",
            (tracker) =>
            {
                float sociability = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability); //-1~1
                return 1f + 0.25f * sociability;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
    }
}
