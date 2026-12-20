using LudeonTK;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_DebugActions
    {
        [TweakValue("Rimpsyche", 0, 0)]
        public static bool TestActionsIsRomantic = true;

        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void ReportCrush(Pawn pawn)
        {
            var crushIdNumber = RPR_FlirtUtility.GetCrushPawnIdNumber(pawn);
            if (crushIdNumber != -1)
            {
                Log.Message($"{pawn.Name} is crushing on someone with id: {crushIdNumber}");
                return;
            }
            Log.Message($"{pawn.Name} has no crush");
        }

        //Romance timers for in-game testing: drift, sex as attention, dates, relationship value. Lifespan shown is the base (patience-adjusted one is private in Core).
        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void LogRomanceTimers(Pawn pawn)
        {
            var psyche = pawn.compPsyche();
            if (psyche?.Enabled != true) return;
            int now = Find.TickManager.TicksGame;
            var rel = psyche.Relationship;
            var sb = new StringBuilder($"[RPR] {pawn.LabelShort} — romance timers (tick {now})\n");
            sb.Append($"  since last flirt: {Days(rel.TicksSinceLastFlirt)} (recency x{RPR_FlirtUtility.GetRecencyFactor(rel.TicksSinceLastFlirt):F2}) | since last date/hangout (shared break): {Days(rel.TicksSinceLastDateHangout)}");
            sb.Append($" | lovin cooldown left: {Days(Mathf.Max(0, pawn.mindState.canLovinTick - now))} | sex need: {RPR_LovinUtility.GetSexNeed(pawn):F2}");
            int crushId = RPR_FlirtUtility.GetCrushPawnIdNumber(pawn);
            float crushStrength = crushId == -1 ? 0f : Mathf.InverseLerp(0f, (1f - DefOfRPR.RPR_Smitten.lerpOpinionToZeroAfterDurationPct) * DefOfRPR.RPR_Smitten.DurationTicks, rel.crushEndTick - now);
            sb.Append($" | crush: {(crushId == -1 ? "none" : $"{crushId} (strength {crushStrength:F2})")}\n");
            foreach (var r in pawn.relations.DirectRelations)
            {
                if (!psyche.TryGetRomanticRelationDef(r.otherPawn, out var def) || def != r.def) continue;
                int sinceRomance = rel.GetTickSinceLastRomanticInteractionWith(r.otherPawn);
                sb.Append($"  {r.otherPawn.LabelShort} ({def.label}): last romance {(sinceRomance == int.MaxValue ? "never" : Days(sinceRomance) + " ago")}");
                if (RimpsycheDatabase.RelationCullTick.TryGetValue(def, out int cull)) sb.Append($" (drifts at {Days(cull)})");
                int sinceLovin = rel.TicksSinceLastLovinWith(r.otherPawn);
                sb.Append($" | last lovin {(sinceLovin == int.MaxValue ? "never" : Days(sinceLovin) + " ago")}");
                sb.Append($" | together {Days(now - r.startTicks)}");
                if (RimpsycheDatabase.RelationMaxAgeTick.TryGetValue(def, out int maxAge)) sb.Append($" (base lifespan {Days(maxAge)})");
                int sinceDate = RPR_InteractionUtility.TicksSinceLastDateWith(pawn, r.otherPawn);
                sb.Append($" | last date with: {(sinceDate == int.MaxValue ? "never" : Days(sinceDate))}");
                sb.Append($" | flirt bonus {(RPR_InteractionUtility.ActivitiesOnCoolDown(psyche, r.otherPawn.compPsyche()) ? "off (activity cooldown)" : "on")}");
                if (def == DefOfRPR.RPR_Date)
                    sb.Append($" | call-off if next date pleasant {RPR_HangoutDriver.CallOffChance(pawn, r.otherPawn, 2):P0} / so-so {RPR_HangoutDriver.CallOffChance(pawn, r.otherPawn, 1):P0} / awful {RPR_HangoutDriver.CallOffChance(pawn, r.otherPawn, 0):P0}");
                else if (def == DefOfRPR.RPR_Sweetheart)
                    sb.Append($" | call-off if next hangout awkward {RPR_HangoutDriver.CallOffChance(pawn, r.otherPawn, 0):P0}");
                sb.Append($" | relationship {psyche.Sexuality.GetRelationshipWith(r.otherPawn):F3}\n");
            }
            float tolerance = psyche.Evaluate(RimpsycheDatabase.RebuffTolerance);
            sb.Append($"  rebuff tolerance {tolerance:F2} (flirts blocked while a rejection stings more than this)\n");
            var memories = pawn.needs.mood.thoughts.memories.Memories;
            foreach (var other in pawn.Map.mapPawns.SpawnedPawnsInFaction(pawn.Faction))
            {
                if (other == pawn) continue;
                Thought_Memory wentNowhere = null;
                Thought_Memory shutDown = null;
                for (int i = 0; i < memories.Count; i++)
                {
                    if (memories[i].otherPawn == other && memories[i].def == RimpsycheDatabase.WentNowhereThoughtDef) wentNowhere = memories[i];
                    if (memories[i].otherPawn == other && memories[i].def == RimpsycheDatabase.ShutDownThoughtDef) shutDown = memories[i];
                }
                int rainCheckTick = rel.TryGetRainCheck(other);
                bool hasRainCheck = rainCheckTick > now;
                float sting = psyche.Sexuality.GetRebuffSting(other); //Same value the flirt check reads
                if (sting <= 0f && wentNowhere == null && shutDown == null && !hasRainCheck) continue;
                sb.Append($"  {other.LabelShort}:");
                if (sting > 0f)
                {
                    float otherTolerance = tolerance;
                    if (other.thingIDNumber == crushId) otherTolerance += RPR_InteractionWorker_Flirt.CrushRebuffTolerance * crushStrength;
                    sb.Append($" rejection sting {sting:F2} vs tolerance {otherTolerance:F2}{(other.thingIDNumber == crushId ? " (crush)" : "")}");
                    sb.Append(sting > otherTolerance ? " -> flirts blocked" : " -> not blocking");
                }
                if (wentNowhere != null) sb.Append($" | went nowhere lock {Days(wentNowhere.DurationTicks - wentNowhere.age)} left");
                if (shutDown != null) sb.Append($" | shut down, {rel.RejectionCount(other)} in a row, {Days(shutDown.DurationTicks - shutDown.age)} left -> {(rel.RomanceBlockedWith(other) ? "romance blocked" : "lifted")}");
                if (hasRainCheck) sb.Append($" | promised date {Days(rainCheckTick - now)} left");
                sb.Append('\n');
            }
            var moodGroups = new List<Thought>();
            pawn.needs.mood.thoughts.GetDistinctMoodThoughtGroups(moodGroups);
            float moduleMood = 0f;
            float lovinMood = 0f;
            sb.Append("  mood:");
            foreach (var group in moodGroups)
            {
                bool isLovin = group.def == ThoughtDefOf.GotSomeLovin;
                if (!isLovin && group.def.modContentPack != DefOfRPR.RPR_HadDate.modContentPack) continue;
                float offset = pawn.needs.mood.thoughts.MoodOffsetOfGroup(group);
                if (isLovin) lovinMood += offset;
                else moduleMood += offset;
                sb.Append($" {group.LabelCap} {offset:+0.0;-0.0} |");
            }
            sb.Append($" module total {moduleMood:+0.0;-0.0}, vanilla lovin {lovinMood:+0.0;-0.0}, mood now {pawn.needs.mood.CurLevelPercentage:P0}\n");

            var dateDef = DefOfRPR.RPR_HadDate;
            sb.Append($"  date/hangout memories (date def: stagesStack {dateDef.stagesStack}, cap per partner {dateDef.stackLimitForSameOtherPawn}, {dateDef.durationDays} d, stage opinions {string.Join("/", dateDef.stages.Select(s => s.baseOpinionOffset))}):");
            var dateMems = new List<Thought_MemorySocial>();
            for (int i = 0; i < memories.Count; i++)
            {
                if ((memories[i].def == dateDef || memories[i].def == DefOfRPR.RPR_HadHangout) && memories[i] is Thought_MemorySocial dateMem) dateMems.Add(dateMem);
            }
            if (dateMems.Count == 0) sb.Append(" none\n");
            else
            {
                sb.Append('\n');
                foreach (var partnerMems in dateMems.GroupBy(m => m.otherPawn))
                {
                    sb.Append($"    {partnerMems.Key?.LabelShort ?? "null"} x{partnerMems.Count()}:");
                    foreach (var m in partnerMems.OrderByDescending(m => m.age))
                        sb.Append($" [{(m.def == dateDef ? "date" : "hangout")} stage {m.CurStageIndex}, stored {m.opinionOffset:0.##}, now {m.OpinionOffset():0.00}, age {Days(m.age)}, left {Days(m.DurationTicks - m.age)}]");
                    sb.Append('\n');
                }
            }
            Log.Message(sb.ToString());
            static string Days(int ticks) => (ticks / 60000f).ToString("F1") + " d";
        }

        [DebugAction("Rimpsyche", null, false, false, false, false, false, 0, false, actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.PlayingOnMap, displayPriority = 1000)]
        public static void DisplayRelationshipVariables(Pawn pawn)
        {
            var pawnPsyche = pawn.compPsyche();
            if (pawnPsyche?.Enabled != true)
                return;
            List<TableDataGetter<Pawn>> list = new List<TableDataGetter<Pawn>>
            {
                new TableDataGetter<Pawn>("target", (Pawn p) => p.LabelCap),
                new TableDataGetter<Pawn>("kind label", (Pawn p) => p.KindLabel),
                new TableDataGetter<Pawn>("lodger", (Pawn p) => p.IsQuestLodger()),
                new TableDataGetter<Pawn>("can form relation", (Pawn p) => RPR_Utility.CanCreateRomanticRelation(pawn, p)),
                new TableDataGetter<Pawn>("gender", (Pawn p) => p.gender.GetLabel()),
                new TableDataGetter<Pawn>("convo score", (Pawn p) => RPR_FlirtUtility.GetConvoScore(pawn, p, out int _)),
                new TableDataGetter<Pawn>("Sweet Factor", (Pawn p) => SweetFactor(pawn)),
                new TableDataGetter<Pawn>("Steamy Factor", (Pawn p) => SteamyFactor(pawn)),
                new TableDataGetter<Pawn>("Approach", (Pawn p) => RelationshipApproach(pawn, p)),
                new TableDataGetter<Pawn>("Rom select", (Pawn p) => RPR_Utility.RomanceWorker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("Smitten select", (Pawn p) => DefOfRPR.RPR_RomanticInteraction_DevelopCrush.Worker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("Flirt select", (Pawn p) => DefOfRPR.RPR_RomanticInteraction_StartFlirt.Worker.RandomSelectionWeight(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("sweet score", (Pawn p) => GetSweetScore(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("sweet success", (Pawn p) => GetSweetSuccessChance(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("steamy score", (Pawn p) => GetSteamyScore(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("steamy success", (Pawn p) => GetSteamySuccessChance(pawn, p).ToString("F3")),
                new TableDataGetter<Pawn>("hookup modesty factor", (Pawn p) => (p.compPsyche().TryGetRomanticRelationDef(pawn, out _) ? 1f : p.compPsyche().Evaluate(RelationshipFormula.RPR_HookupModestyFactor)).ToString("F3")),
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
        public static string SweetFactor(Pawn initiator)
        {
            var initPsyche = initiator.compPsyche();
            float initSweetFactor = initPsyche.Evaluate(RelationshipFormula.RPR_sweetFactor); //0.75~1.25
            return initSweetFactor.ToString("F3");
        }
        public static string SteamyFactor(Pawn initiator)
        {
            var initPsyche = initiator.compPsyche();
            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            return steamyFactor.ToString("F3");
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
            float convoScore = RPR_FlirtUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)

            //Steamy Score
            float steamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            float initSexdrive = RPR_LovinUtility.SteamySexdriveFactor(initiator);
            float initNeedFactor = RPR_LovinUtility.SteamyNeedFactor(initiator);
            float steamyScore = 5f * steamyFactor * initSexdrive * initNeedFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)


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
            float convoScore = RPR_FlirtUtility.GetConvoScore(initiator, recipient, out int convoCount);
            float sweetScore = convoScore * initSweetFactor * relationship; //Score * (0.75~1.375) || (Optimal), 3.6363(=5), 5.81818(=8) | (Worst) 6.667(=5), 10.667(=8)
            return sweetScore;
        }
        public static float GetSweetSuccessChance(Pawn initiator, Pawn recipient)
        {
            var reciPsyche = recipient.compPsyche();

            //Success Chance (Uses recipient's factors)
            float reciSweetOffset = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetReceiveOffset); //-1~1
            float reciSweetFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_sweetReceiveFactor); //0.9~1.1
            float reciFlirtedScore = RPR_FlirtUtility.GetFlirtScore(recipient, initiator);
            float scoreOffset = reciFlirtedScore + RPR_FlirtUtility.GetCrushScoreOffset(recipient, initiator); //0~3 + 0~1.5 : 0~4.5
            float reciConvoScore = RPR_FlirtUtility.GetConvoScore(recipient, initiator, out _);

            float sweetBase = RPR_FlirtUtility.ConvoScoreCurve(reciConvoScore + reciSweetOffset + scoreOffset) * (reciSweetFactor + 0.05f * reciFlirtedScore); //-->4:0~[0.333]~0.956 | 5: 0.333~[0.5]~0.986 | 8: 0.667~[0.714]~1 | 9: 0.714~[0.75]~1
            float sweetSuccessChance = InteractionWorker_RomanceAttempt.SuccessChance(initiator, recipient, sweetBase);
            if (sweetSuccessChance > 0f)
                sweetSuccessChance = RPR_FlirtUtility.AdjustSuccessChanceMaxOpinion(50f, sweetSuccessChance, recipient.relations.OpinionOf(initiator));
            return sweetSuccessChance;
        }
        public static float GetSteamyScore(Pawn initiator, Pawn recipient)
        {
            var initPsyche = initiator.compPsyche();
            float initSteamyFactor = initPsyche.Evaluate(RelationshipFormula.RPR_SteamyFactor); //0.6375 ~ 1.4375
            float initSexdrive = RPR_LovinUtility.SteamySexdriveFactor(initiator); //0 ~ [1] ~ 1.25 cap
            float initNeedFactor = RPR_LovinUtility.SteamyNeedFactor(initiator);
            float steamyScore = 5f * initSteamyFactor * initSexdrive * initNeedFactor; // 3.1875~[5]~7.1875 * (sexdrive) * (0.6375 ~ 1.4375)
            return steamyScore;
        }
        public static float GetSteamySuccessChance(Pawn initiator, Pawn recipient)
        {
            var reciPsyche = recipient.compPsyche();

            //Success Chance (Uses recipient's factors)
            float reciLiberalFactor = reciPsyche.Evaluate(RelationshipFormula.RPR_LiberalFactor); //0.75~1.25
            float reciFlirtedScore = RPR_FlirtUtility.GetFlirtScore(recipient, initiator);
            float reciCrushOffset = RPR_FlirtUtility.GetCrushScoreOffset(recipient, initiator);
            float steamySuccessChance = RPR_FlirtUtility.GetSteamySuccessChance(initiator, recipient, reciLiberalFactor, reciFlirtedScore + reciCrushOffset);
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
                            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient) || !DefOfRPR.RPR_SeatedDateHangout.Worker.TryExecute(initiator, recipient, TestActionsIsRomantic ? RPR_InteractionUtility.RomanticHangoutKind(initiator, recipient) : HangoutKind.Friendly))
                                Log.Message($"Can't do activities now.");
                            return;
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
                            Log.Message($"Debug Joy Date test: {initiator.LabelShort} -> {recipient.LabelShort}");
                            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient) || !DefOfRPR.RPR_JoyDateHangout.Worker.TryExecute(initiator, recipient, TestActionsIsRomantic ? RPR_InteractionUtility.RomanticHangoutKind(initiator, recipient) : HangoutKind.Friendly))
                                Log.Message($"Can't do activities now.");
                            return;
                        }
                    }
                }
            );
        }
        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void TestMingle(Pawn initiator)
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
                            Log.Message($"Debug Mingle test: {initiator.LabelShort} -> {recipient.LabelShort}");
                            if (!RPR_InteractionUtility.CanEverDoActivitiesNow(initiator, recipient) || !DefOfRPR.RPR_MingleHangout.Worker.TryExecute(initiator, recipient, TestActionsIsRomantic ? RPR_InteractionUtility.RomanticHangoutKind(initiator, recipient) : HangoutKind.Friendly))
                                Log.Message($"Can't do activities now.");
                            return;
                        }
                    }
                }
            );
        }
        [DebugAction("Rimpsyche", actionType = DebugActionType.ToolMapForPawns, allowedGameStates = AllowedGameStates.Playing)]
        public static void TestFlirtHookup(Pawn initiator)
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
                            var initPsyche = initiator.compPsyche();
                            var reciPsyche = recipient.compPsyche();
                            if (initPsyche?.Enabled != true)
                            {
                                Log.Message($"{initiator.LabelShort} has no psyche");
                                continue;
                            }
                            if (reciPsyche?.Enabled != true)
                            {
                                Log.Message($"{recipient.LabelShort} has no psyche");
                                continue;
                            }
                            Log.Message($"Debug Flirt hookup test: {initiator.LabelShort} -> {recipient.LabelShort}");
                            var result = RPR_FlirtUtility.TryHookupOrGood(initiator, initPsyche, recipient, reciPsyche);
                            Log.Message($"rulePackGotten: {result.defName}");
                            return;
                        }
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
                            if (!DefOfRPR.RPR_LovinHookup.Worker.TryExecute(initiator, recipient))
                                Log.Message($"Can't do activities now.");
                            return;
                        }
                    }
                }
            );
        }
    }
}