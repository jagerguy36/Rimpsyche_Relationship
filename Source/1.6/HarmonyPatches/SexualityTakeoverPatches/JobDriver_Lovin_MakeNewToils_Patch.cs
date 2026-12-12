using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Maux36.RimPsyche.Relationship
{
    [HarmonyPatch(typeof(JobDriver_Lovin), "MakeNewToils")]
    public static class JobDriver_Lovin_MakeNewToils_Patch
    {
        public static IEnumerable<Toil> Postfix(IEnumerable<Toil> __result, JobDriver_Lovin __instance, TargetIndex ___PartnerInd)
        {
            bool found = false;
            foreach (var toil in __result)
            {
                if (toil.debugName == "LayDown")
                {
                    found = true;
                    if (__instance.job != null)
                    {
                        var pawn = __instance.pawn;
                        var partner = (Pawn)__instance.job.GetTarget(___PartnerInd);
                        toil.AddFinishAction(delegate
                        {
                            var pawnPsyche = pawn.compPsyche();
                            if (pawnPsyche == null) return;
                            pawnPsyche.Relationship.RegisterRomanceInteraction(partner);
                            pawnPsyche.Relationship.Notify_LovinWith(partner); //Each pawn's driver records its own side.
                            if (pawnPsyche.Enabled) pawnPsyche.Sexuality.IncrementRelationshipWith(partner, 0.01f);
                        });
                    }
                }
                yield return toil;
            }
            if (!found) Log.ErrorOnce("[Rimpsyche - Relationship] found no LayDown toil in JobDriver_Lovin.", 0x52505201);
        }
    }
}
