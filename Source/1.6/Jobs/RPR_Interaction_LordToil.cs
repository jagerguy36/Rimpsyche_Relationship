using Verse.AI;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship
{
    public class RPR_Interaction_LordToil : LordToil
    {
        public override bool AllowSatisfyLongNeeds => false;
        public override bool AllowSelfTend => false;

        public override void UpdateAllDuties()
        {
            for (int i = 0; i < lord.ownedPawns.Count; i++)
                lord.ownedPawns[i].mindState.duty = new PawnDuty(DefOfRPR.RPR_InteractionDuty);
        }
    }
}
