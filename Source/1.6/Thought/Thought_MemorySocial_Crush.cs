using RimWorld;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    public class Thought_MemorySocial_Crush : Thought_MemorySocial
    {
        public override bool ShouldDiscard
        {
            get
            {
                if (age > DurationTicks) return true;
                if (otherPawn != null && opinionOffset != 0f)
                {
                    if (otherPawn.Dead)
                    {
                        //Non-tick related cleaning. Should notify the thought holder's compPsyche
                        var compPsyche = pawn.compPsyche();
                        if (compPsyche?.Enabled == true)
                            compPsyche.Relationship.crushEndTick = Find.TickManager.TicksGame;
                        //Increase the age so that it won't get past the initial check.
                        age = DurationTicks + 300;
                        return true;
                    }
                    return false;
                }
                else
                {
                    //Other pawn is null or opinio offset is 0: Non-tick related cleaning. Should notify the thought holder's compPsyche
                    var compPsyche = pawn.compPsyche();
                    if (compPsyche?.Enabled == true)
                    compPsyche.Relationship.crushEndTick = Find.TickManager.TicksGame;
                    //Increase the age so that it won't get past the initial check.
                    age = DurationTicks + 300;
                    return true;
                }
            }
        }
    }
}
