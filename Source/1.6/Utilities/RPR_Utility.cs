using RimWorld;

namespace Maux36.RimPsyche.Relationship
{
    public static class RPR_Utility
    {
        private static InteractionWorker_RomanceAttempt RomanceWorkerInt;
        public static InteractionWorker_RomanceAttempt RomanceWorker
        {
            get
            {
                RomanceWorkerInt ??= new InteractionWorker_RomanceAttempt();
                return RomanceWorkerInt;
            }
        }
    }
}
