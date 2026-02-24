using Verse;

namespace Mia
{
    public static class ActionHighNoonUtility
    {
        private const float CoverMultiplier = 1.25f;
        private static GameConditionDef highNoonDef;

        public static float GetCoverMultiplier(Map map)
        {
            if (map?.gameConditionManager == null) return 1f;
            if (highNoonDef == null)
            {
                highNoonDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_HighNoon");
            }
            if (highNoonDef == null) return 1f;
            return map.gameConditionManager.ConditionIsActive(highNoonDef) ? CoverMultiplier : 1f;
        }
    }
}
