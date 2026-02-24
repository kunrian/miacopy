using UnityEngine;
using Verse;

namespace Mia
{
    public static class ActionFamilyHeroUtility
    {
        private const int AllyRadius = 6;
        private const float PerAllyMultiplier = 0.9f;
        private static GameConditionDef familyHeroDef;

        public static float GetDamageMultiplier(Pawn pawn)
        {
            if (!IsEligiblePawn(pawn)) return 1f;
            Map map = pawn.Map;
            if (map == null || !IsFamilyHeroActive(map)) return 1f;

            int nearbyAllies = CountNearbyAllies(pawn, map);
            if (nearbyAllies <= 0) return 1f;

            return Mathf.Pow(PerAllyMultiplier, nearbyAllies);
        }

        private static bool IsEligiblePawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead || !pawn.Spawned) return false;
            if (!pawn.IsColonist || pawn.IsPrisonerOfColony) return false;
            return true;
        }

        private static int CountNearbyAllies(Pawn pawn, Map map)
        {
            var colonists = map?.mapPawns?.FreeColonistsSpawned;
            if (colonists == null) return 0;

            int count = 0;
            for (int i = 0; i < colonists.Count; i++)
            {
                Pawn other = colonists[i];
                if (other == null || other == pawn || other.Dead || !other.Spawned) continue;
                if (other.IsPrisonerOfColony) continue;
                if (other.Position.DistanceTo(pawn.Position) <= AllyRadius)
                {
                    count++;
                }
            }

            return count;
        }

        public static bool IsFamilyHeroActive(Map map)
        {
            if (map?.gameConditionManager == null) return false;
            if (familyHeroDef == null)
            {
                familyHeroDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_FamilyHero");
            }
            if (familyHeroDef == null) return false;
            return map.gameConditionManager.ConditionIsActive(familyHeroDef);
        }
    }
}
