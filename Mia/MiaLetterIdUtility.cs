using RimWorld;
using Verse;

namespace Mia
{
    internal static class MiaLetterIdUtility
    {
        private static int nextTemporaryLoadLetterId = int.MinValue;

        public static int GetNextRuntimeLetterId()
        {
            UniqueIDsManager uniqueIDsManager = Find.UniqueIDsManager;
            if (uniqueIDsManager != null)
            {
                return uniqueIDsManager.GetNextLetterID();
            }

            return GetNextTemporaryLoadLetterId();
        }

        public static void EnsureValidIdForLoad(Letter letter)
        {
            if (letter == null || letter.ID > 0)
            {
                return;
            }

            if (Scribe.mode == LoadSaveMode.LoadingVars)
            {
                // During LoadingVars, UniqueIDsManager may not be loaded from save yet.
                // Assign a temporary negative ID to avoid duplicate Letter_0 conflicts.
                letter.ID = GetNextTemporaryLoadLetterId();
                return;
            }

            if (Scribe.mode == LoadSaveMode.ResolvingCrossRefs || Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                letter.ID = GetNextRuntimeLetterId();
            }
        }

        private static int GetNextTemporaryLoadLetterId()
        {
            int id = nextTemporaryLoadLetterId;
            nextTemporaryLoadLetterId++;
            if (nextTemporaryLoadLetterId >= 0)
            {
                nextTemporaryLoadLetterId = int.MinValue;
            }

            return id;
        }
    }
}
