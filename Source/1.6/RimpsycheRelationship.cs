using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationship : Mod
    {
        public RimpsycheRelationship(ModContentPack content) : base(content)
        {
            if (ModLister.GetActiveModWithIdentifier("maux36.rimpsyche", ignorePostfix: true) == null)
            {
                Log.Error("[Rimpsyche - Relationship] Rimpsyche not loaded. The dependency was not met and the game will not run correctly");
            }
            if (Rimpsyche_Utility.IsModActive("maux36.rimpsyche.relationship.ql"))
            {
                Log.Message("[Rimpsyche - Relationship] QuickLove Addon loaded");
                RimpsycheRelationshipSettings.EnableHookupNudity = true;
            }
        }
    }
}
