using RimWorld;
using UnityEngine;

namespace Maux36.RimPsyche.Relationship
{
    public class Thought_MemorySocial_ShutDown : Thought_MemorySocial
    {
        //Full for 3 days, down to 30% at day 10. Vanilla's fade (lerpOpinionToZeroAfterDurationPct) takes the rest to 0.
        public override float OpinionOffset()
        {
            return base.OpinionOffset() * Mathf.Lerp(1f, 0.3f, Mathf.InverseLerp(3f * 60000f, 10f * 60000f, age));
        }
    }
}
