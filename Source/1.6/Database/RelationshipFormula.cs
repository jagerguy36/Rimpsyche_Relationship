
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
        public static RimpsycheFormula RPR_sweetReceiveOffset = new(
            "RPR_sweetReceiveOffset",
            (tracker) =>
            {
                float sweetFactor = tracker.Evaluate(RPR_sweetFactor); //0.75~1.25
                return 4f * (sweetFactor - 1f); //-1~1
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_sweetReceiveFactor = new(
            "RPR_sweetReceiveFactor",
            (tracker) =>
            {
                float sweetFactor = tracker.Evaluate(RPR_sweetFactor); //0.75~1.25
                return 1f + 0.4f * (sweetFactor - 1f); //0.9~1.1
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_SteamyFactor = new(
            "RPR_SteamyFactor",
            (tracker) =>
            {
                float liberalFactor = tracker.Evaluate(RPR_LiberalFactor); //0.75~1.25
                float forwardnessFactor = tracker.Evaluate(RPR_ForwardnessFactor); //0.85~1.15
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
        public static RimpsycheFormula RPR_HookupModestyFactor = new(
            "RPR_HookupModestyFactor",
            (tracker) =>
            {
                float propriety = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Propriety); //-1~1
                float openness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Openness); //-1~1
                float modesty = Mathf.Max(0f, propriety) * (3f - openness) * 0.25f; //0~1.
                return 1f - 0.25f * modesty; //0.75~1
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
                return 1f - 0.25f * sociability - 0.1f * passion - 0.15f * talkativeness;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_HangoutLowbound = new(
            "RPR_HangoutLowbound",
            (tracker) =>
            {
                float sociability = 1f + tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability); //0~2
                float trust = 1f + tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Trust); //0~2
                return 0.1f * sociability * trust; //0~0.4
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
        public static RimpsycheFormula RPR_RelationFocusFactor = new(
            "RPR_RelationFocusFactor",
            (tracker) =>
            {
                return tracker.GetPersonalityAsMult(PersonalityDefOf.Rimpsyche_Focus, 2f); //0.5~2
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula RPR_CheatedBreakupFactor = new(
            "RPR_CheatedBreakupFactor",
            (tracker) =>
            {
                float trust = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Trust);
                float passion =tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
                float emotionality = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Emotionality);
                float betrayal = 1f + 0.25f * trust + 0.15f * passion + 0.10f * emotionality; //0.5~1.5

                float expectation = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Expectation);
                float confidence = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence);
                float outrage = 1f + 0.25f * expectation + 0.15f * confidence; //0.6~1.4

                float loyalty = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty);
                float compassion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Compassion);
                float optimism = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Optimism);
                float forgiveness = 1f - 0.15f * loyalty - 0.10f * compassion - 0.05f * optimism; //0.7~1.3

                return betrayal * outrage * forgiveness; //0.21~[1]~2.73
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
    }
}
