using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch]
    public static class Disposition_ExistingLovePartnersId_Patch
    {
        public static bool Prepare() => Rimpsyche_Utility.IsModActive("maux36.rimpsyche.disposition");
        static MethodBase TargetMethod() => AccessTools.Method("Maux36.RimPsyche.Disposition.ShameUtil:ExistingLovePartnersId");
        public static void Postfix(Pawn pawn, HashSet<int> __result)
        {
            List<DirectPawnRelation> relations = pawn.relations.DirectRelations;
            for (int i = 0; i < relations.Count; i++)
            {
                if (RelationshipDatabase.ConsummatedRelationsHash.Contains(relations[i].def) && relations[i].otherPawn.Spawned)
                    __result.Add(relations[i].otherPawn.thingIDNumber);
            }
        }
    }
}
