using Verse;

namespace Mia
{
    public static class ActionOneShotUtility
    {
        private const float DamageMultiplier = 5f;
        private static GameConditionDef oneShotDef;

        public static float GetDamageMultiplier(Map map)
        {
            if (!IsOneShotActive(map)) return 1f;
            return DamageMultiplier;
        }

        public static bool IsOneShotActive(Map map)
        {
            if (map?.gameConditionManager == null) return false;
            if (oneShotDef == null)
            {
                oneShotDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_OneShot");
            }
            if (oneShotDef == null) return false;
            return map.gameConditionManager.ConditionIsActive(oneShotDef);
        }
    }
}
