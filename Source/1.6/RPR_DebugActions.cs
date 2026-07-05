using LudeonTK;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_DebugActions
    {
        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void ReportCrush(Pawn pawn)
        {
            var crushIdNumber = RelationUtility.GetCrushPawnIdNumber(pawn);
            if (crushIdNumber != -1)
            {
                Log.Message($"{pawn.Name} is crushing on someone with id: {crushIdNumber}");
                return;
            }
            Log.Message($"{pawn.Name} has no crush");
        }

        [DebugAction("Rimpsyche", null, false, false, false, false, false, 0, false, actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void DisplayRelationshipVariables(Pawn pawn)
        {
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled != true)
                return;
            List<TableDataGetter<Pawn>> list = new List<TableDataGetter<Pawn>>
            {
                new TableDataGetter<Pawn>("name", (Pawn p) => p.LabelCap),
                new TableDataGetter<Pawn>("kind label", (Pawn p) => p.KindLabel),
                new TableDataGetter<Pawn>("gender", (Pawn p) => p.gender.GetLabel()),
                new TableDataGetter<Pawn>("our convo score", (Pawn p) => RelationUtility.GetConvoScore(pawn, p, out int _)),
                new TableDataGetter<Pawn>("my Approach", (Pawn p) => RelationshipApproach(pawn, p)),
                new TableDataGetter<Pawn>("my Base RomSelection Chance", (Pawn p) => RelationUtility.RomanceWorker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my Flirt Attempt Chance", (Pawn p) => DefOfRPR.RPR_RomanticInteraction_Flirt.Worker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my sweet success chance", (Pawn p) => GetSweetSuccessChance(pawn, p).ToString("F3")),
                //new TableDataGetter<Pawn>("my steamy success chance", (Pawn p) => (RelationUtility.RomanceWorker.RandomSelectionWeight(p, pawn) * RPR_InteractionWorker_Flirt.GetNeedFactor(p)).ToString("F3")),
                new TableDataGetter<Pawn>("their Approach", (Pawn p) => RelationshipApproach(p, pawn)),
                new TableDataGetter<Pawn>("their Base RomSelection Chance", (Pawn p) => RelationUtility.RomanceWorker.RandomSelectionWeight(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their Flirt Attempt Chance", (Pawn p) => DefOfRPR.RPR_RomanticInteraction_Flirt.Worker.RandomSelectionWeight(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their sweet success chance", (Pawn p) => GetSweetSuccessChance(p, pawn).ToString("F3")),
                //new TableDataGetter<Pawn>("their steamy success chance", (Pawn p) => (RelationUtility.RomanceWorker.RandomSelectionWeight(pawn, p) * RPR_InteractionWorker_Flirt.GetNeedFactor(pawn)).ToString("F3"))
            };
            DebugTables.MakeTablesDialog(from x in pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction)
                                         where x != pawn && x.compPsyche()?.Enabled == true
                                         select x, list.ToArray());
        }
        public static string RelationshipApproach(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var initPersonality = initPsyche.Personality;
            var initSexuality = initPsyche.Sexuality;
            var reciPsyche = recipient.compPsyche();
            var reciPersonality = reciPsyche.Personality;
            var reciSexuality = reciPsyche.Sexuality;

            //Sweet Chance
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initSexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Chance
            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            //TODO: Sexdrive should be extracted to a public method so that it can be patched if RJW or Intimacy is loaded
            float initSexdrive = 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb (* sexdrive)
            float steamyScore = 5f * initSexdrive * steamyFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)


            if (steamyScore <= sweetScore)
            {
                return "Sweet";
            }
            else
            {
                return "Steamy";
            }
        }
        public static float GetSweetSuccessChance(Pawn initiator, Pawn recipient)
        {
            var reciPsyche = recipient.compPsyche();
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);

            //Success Chance (Uses recipient's factors)
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float flirtedScore = 0f; //0.1f * flirted opinion. Successful flirts helps via flirtScore.
            float sweetBase = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f))) * reciSweetFactor; //--> 5: 0.375~[0.5]~0.625 | 8: 0.6~[0.8]~1 
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase); //becomes 1 if psychic bond is formed. Otherwise, normal calculation using Clamp(base * SRC * Part * Opin)
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = RelationUtility.AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));
            return sweetSuccessChance;
        }
    }
}