using RimWorld;
using Verse;

namespace Mia
{
    public class GameCondition_ActionBulletTime : GameCondition
    {
        private const int ApplyInterval = 2500;
        private HediffDef hediffDef;

        public override void Init()
        {
            base.Init();
            hediffDef = DefDatabase<HediffDef>.GetNamedSilentFail("Mia_Action_BulletTime");
            ApplyHediff();
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            if (Find.TickManager.TicksGame % ApplyInterval == 0)
            {
                ApplyHediff();
            }
        }

        public override void End()
        {
            RemoveHediff();
            base.End();
        }

        private void ApplyHediff()
        {
            Map map = SingleMap;
            if (map?.mapPawns?.AllPawnsSpawned == null || hediffDef == null) return;

            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!IsEligiblePawn(pawn)) continue;

                var existing = pawn.health?.hediffSet?.GetFirstHediffOfDef(hediffDef);
                if (existing == null)
                {
                    pawn.health?.AddHediff(hediffDef);
                }
            }
        }

        private void RemoveHediff()
        {
            Map map = SingleMap;
            if (map?.mapPawns?.AllPawnsSpawned == null || hediffDef == null) return;

            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (pawn?.health?.hediffSet == null) continue;

                var existing = pawn.health.hediffSet.GetFirstHediffOfDef(hediffDef);
                if (existing != null)
                {
                    pawn.health.RemoveHediff(existing);
                }
            }
        }

        private static bool IsEligiblePawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return false;
            if (!pawn.Spawned) return false;
            return pawn.RaceProps != null && pawn.RaceProps.Humanlike;
        }
    }
}
