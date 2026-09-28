using RimWorld;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche.Relationship
{
    [StaticConstructorOnStartup]
    public class RelationDB
    {
        public static HashSet<int> NonBuddyLoveRelationsHash = [];
        public static HashSet<int> NonCommittedRelationsHash = [];
        public static HashSet<int> LoveRelationsHash = [];
        public static HashSet<int> ExRelationsHash = [];

        static RelationDB()
        {
            Initialize();
        }
        public static void Initialize()
        {
            //Romantic relations minus lovebuddy
            NonBuddyLoveRelationsHash.Add(DefOfRPR.RPR_Sweetheart.shortHash);
            NonBuddyLoveRelationsHash.Add(DefOfRPR.RPR_Date.shortHash);
            NonBuddyLoveRelationsHash.Add(DefOfRPR.RPR_Lovefriend.shortHash);
            NonBuddyLoveRelationsHash.Add(PawnRelationDefOf.Lover.shortHash);
            NonBuddyLoveRelationsHash.Add(PawnRelationDefOf.Fiance.shortHash);
            NonBuddyLoveRelationsHash.Add(PawnRelationDefOf.Spouse.shortHash);

            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Lovebuddy.shortHash);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Sweetheart.shortHash);
            NonCommittedRelationsHash.Add(DefOfRPR.RPR_Date.shortHash);

            LoveRelationsHash.Add(DefOfRPR.RPR_Lovebuddy.shortHash);
            LoveRelationsHash.Add(DefOfRPR.RPR_Sweetheart.shortHash);
            LoveRelationsHash.Add(DefOfRPR.RPR_Date.shortHash);
            LoveRelationsHash.Add(DefOfRPR.RPR_Lovefriend.shortHash);
            LoveRelationsHash.Add(PawnRelationDefOf.Lover.shortHash);
            LoveRelationsHash.Add(PawnRelationDefOf.Fiance.shortHash);
            LoveRelationsHash.Add(PawnRelationDefOf.Spouse.shortHash);

            ExRelationsHash.Add(PawnRelationDefOf.ExLover.shortHash);
            ExRelationsHash.Add(PawnRelationDefOf.ExSpouse.shortHash);

            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovebuddy);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Sweetheart);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Date);
            SexualityHelper.LoverDefHash.Add(DefOfRPR.RPR_Lovefriend);
        }
    }
}
