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
                new TableDataGetter<Pawn>("convo score", (Pawn p) => RelationUtility.GetConvoScore(pawn, p, out int _)),
                new TableDataGetter<Pawn>("my Approach", (Pawn p) => RelationshipApproach(pawn, p)),
                new TableDataGetter<Pawn>("my Rom select", (Pawn p) => RelationUtility.RomanceWorker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my Flirt select", (Pawn p) => DefOfRPR.RPR_RomanticInteraction_StartFlirt.Worker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my sweet score", (Pawn p) => GetSweetScore(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my sweet chance", (Pawn p) => GetSweetSuccessChance(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my steamy score", (Pawn p) => GetSteamyScore(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("my steamy chance", (Pawn p) => GetSteamySuccessChance(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("their Approach", (Pawn p) => RelationshipApproach(p, pawn)),
                new TableDataGetter<Pawn>("their Rom select", (Pawn p) => RelationUtility.RomanceWorker.RandomSelectionWeight(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their Flirt select", (Pawn p) => DefOfRPR.RPR_RomanticInteraction_StartFlirt.Worker.RandomSelectionWeight(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their sweet score", (Pawn p) => GetSweetScore(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their sweet chance", (Pawn p) => GetSweetSuccessChance(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their steamy score", (Pawn p) => GetSteamyScore(p, pawn).ToString("F3")),
                new TableDataGetter<Pawn>("their steamy chance", (Pawn p) => GetSteamySuccessChance(p, pawn).ToString("F3")),
            };
            DebugTables.MakeTablesDialog(from x in pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction)
                                         where x != pawn && x.compPsyche()?.Enabled == true
                                         select x, list.ToArray());
        }
        [DebugAction("Rimpsyche", null, false, false, false, false, false, 0, false, actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void DisplayDebugVariables(Pawn pawn)
        {
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled != true)
                return;
            List<TableDataGetter<Pawn>> list = new List<TableDataGetter<Pawn>>
            {
                new TableDataGetter<Pawn>("name", (Pawn p) => p.LabelCap),
                new TableDataGetter<Pawn>("kind label", (Pawn p) => p.KindLabel),
                new TableDataGetter<Pawn>("gender", (Pawn p) => p.gender.GetLabel()),
                new TableDataGetter<Pawn>("my logger", (Pawn p) => TempLogger(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("their logger", (Pawn p) => TempLogger(p, pawn).ToString("F3")),
            };
            DebugTables.MakeTablesDialog(from x in pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction)
                                         where x != pawn && x.compPsyche()?.Enabled == true
                                         select x, list.ToArray());
        }
        private static float TempLogger(Pawn initiator, Pawn recipient)
        {
            float score = DefOfRPR.Breakup.Worker.RandomSelectionWeight(initiator, recipient);
            return score;
        }
        public static string RelationshipApproach(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var initPersonality = initPsyche.Personality;
            var initSexuality = initPsyche.Sexuality;
            var reciPsyche = recipient.compPsyche();
            var reciPersonality = reciPsyche.Personality;
            var reciSexuality = reciPsyche.Sexuality;

            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initSexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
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
        public static float GetSweetScore(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            var initSexuality = initPsyche.Sexuality;
            var reciPsyche = recipient.compPsyche();

            //Sweet Score
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float relationship = Mathf.Min(1.1f, 1f + initSexuality.GetRelationshipWith(recipient)); //1~1.1
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)
            return sweetScore;
        }
        public static float GetSweetSuccessChance(Pawn initiator, Pawn recipient)
        {
            var reciPsyche = recipient.compPsyche();
            float convoScore = RelationUtility.GetConvoScore(initiator, recipient, out int convoCount);

            //Success Chance (Uses recipient's factors)
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            float flirtedScore = 0f; //TODO: 0.1f * flirted opinion. Successful flirts helps via flirtScore.
            float sweetBase = (1f - (1f / (Mathf.Max(convoScore + flirtedScore, 4f) - 3f))) * reciSweetFactor; //--> 5: 0.375~[0.5]~0.625 | 8: 0.6~[0.8]~1 
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = RelationUtility.AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));
            return sweetSuccessChance;
        }
        public static float GetSteamyScore(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();

            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            //TODO: Sexdrive should be extracted to a public method so that it can be patched if RJW or Intimacy is loaded
            float initSexdrive = 1f / LovePartnerRelationUtility.LovinMtbSinglePawnFactor(initiator); //Same as  1/vanillaMtb (* sexdrive)
            //Need should also affect this, so that desperate pawns prefer steamy
            float steamyScore = 5f * initSexdrive * steamyFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)
            return steamyScore;
        }
        public static float GetSteamySuccessChance(Pawn initiator, Pawn recipient)
        {
            //Success Chance (Uses recipient's factors)
            float steamyBase = 1f;
            float steamySuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, steamyBase);
            if (steamySuccessChance > 0f)
                steamySuccessChance = RelationUtility.AdjustSuccessChanceMaxOpinion(50f, steamySuccessChance, recipient.relations.OpinionOf(initiator));
            return steamySuccessChance;
        }


        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void TestSeatedDate(Pawn initiator)
        {
            DebugTools.curTool = new DebugTool( "Select recipient",
                delegate
                {
                    IntVec3 cell = UI.MouseCell();
                    if (!cell.InBounds(Find.CurrentMap)) return;
                    foreach (Thing thing in Find.CurrentMap.thingGrid.ThingsAt(cell))
                    {
                        if (thing is Pawn recipient && recipient != initiator)
                        {
                            Log.Message($"Debug Dine Date test: {initiator.LabelShort} -> {recipient.LabelShort}");
                            if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient))
                            {
                                if (DefOfRPR.RPR_SeatedDateHangout.Worker.TryExecute(initiator, recipient, false))
                                    return;
                            }
                            Log.Message($"Can't do activities now.");
                        }
                    }
                }
            );
        }
        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void TestJoyDate(Pawn initiator)
        {
            DebugTools.curTool = new DebugTool("Select recipient",
                delegate
                {
                    IntVec3 cell = UI.MouseCell();
                    if (!cell.InBounds(Find.CurrentMap)) return;
                    foreach (Thing thing in Find.CurrentMap.thingGrid.ThingsAt(cell))
                    {
                        if (thing is Pawn recipient && recipient != initiator)
                        {
                            Log.Message($"Debug Dine Date test: {initiator.LabelShort} -> {recipient.LabelShort}");
                            if (RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient))
                            {
                                if (!DefOfRPR.RPR_JoyDateHangout.Worker.TryExecute(initiator, recipient, false))
                                    return;
                            }
                        }
                        Log.Message($"Can't do activities now.");
                    }
                }
            );
        }

        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void TestHookup(Pawn initiator)
        {
            DebugTools.curTool = new DebugTool("Select recipient",
                delegate
                {
                    IntVec3 cell = UI.MouseCell();
                    if (!cell.InBounds(Find.CurrentMap)) return;
                    foreach (Thing thing in Find.CurrentMap.thingGrid.ThingsAt(cell))
                    {
                        if (thing is Pawn recipient && recipient != initiator)
                        {
                            Log.Message($"Debug Hoookup test: {initiator.LabelShort} -> {recipient.LabelShort}");
                            if (!DefOfRPR.RPR_Hookup.Worker.TryExecute(initiator, recipient))
                                Log.Message($"Can't do activities now.");
                            return;
                        }
                    }
                }
            );
        }
    }
}