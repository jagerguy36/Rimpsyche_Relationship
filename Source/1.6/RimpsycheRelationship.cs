using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class RimpsycheRelationship : Mod
    {
        public RimpsycheRelationship(ModContentPack content) : base(content)
        {
            if (!ModsConfig.IsActive("maux36.rimpsyche"))
            {
                Log.Error("[Rimpsyche Relationship] Rimpsyche not loaded. The dependency was not met and the game will not run correctly");
            }
            if (!ModsConfig.IsActive("maux36.rimpsyche.sexuality"))
            {
                Log.Error("[Rimpsyche Relationship] Rimpsyche - Sexuality module not loaded. The dependency was not met and the game will not run correctly");
            }
        }
    }
}
