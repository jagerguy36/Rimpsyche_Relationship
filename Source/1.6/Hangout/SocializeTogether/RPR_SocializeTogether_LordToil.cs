using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Verse.AI.Group;

namespace Maux36.RimPsyche.Relationship.Hangout.SocializeTogether
{
    public class RPR_SocializeTogether_LordToil : LordToil
    {
        public override bool AllowSatisfyLongNeeds => false;
        public override bool AllowSelfTend => false;

        public override void UpdateAllDuties()
        {
            for (int i = 0; i < lord.ownedPawns.Count; i++)
                lord.ownedPawns[i].mindState.duty = new PawnDuty(DefOfRPR.RPR_DateDuty);
        }
    }
}
