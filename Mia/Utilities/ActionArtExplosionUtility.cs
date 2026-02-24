using RimWorld;
using Verse;

namespace Mia
{
    public static class ActionArtExplosionUtility
    {
        private const float ExplosionRadiusMultiplier = 2f;
        private const float DeathExplosionRadius = 2.5f;
        private const int DeathExplosionDamage = 30;
        private const float DeathExplosionArmorPen = 0.2f;

        private static GameConditionDef artExplosionDef;

        public static float GetExplosionRadiusMultiplier(Map map, ThingDef weapon, ThingDef projectile)
        {
            if (!IsArtExplosionActive(map)) return 1f;
            if (weapon == null && projectile == null) return 1f;
            return ExplosionRadiusMultiplier;
        }

        public static void TryExplodeOnDeath(Pawn pawn)
        {
            if (pawn == null) return;
            Map map = pawn.MapHeld ?? pawn.Map;
            if (map == null) return;
            if (!IsArtExplosionActive(map)) return;

            IntVec3 cell = pawn.PositionHeld;
            if (!cell.IsValid) return;

            GenExplosion.DoExplosion(
                cell,
                map,
                DeathExplosionRadius,
                DamageDefOf.Bomb,
                pawn,
                DeathExplosionDamage,
                DeathExplosionArmorPen);
        }

        private static bool IsArtExplosionActive(Map map)
        {
            if (map?.gameConditionManager == null) return false;
            if (artExplosionDef == null)
            {
                artExplosionDef = DefDatabase<GameConditionDef>.GetNamedSilentFail("Mia_Action_ArtExplosion");
            }
            if (artExplosionDef == null) return false;
            return map.gameConditionManager.ConditionIsActive(artExplosionDef);
        }
    }
}
