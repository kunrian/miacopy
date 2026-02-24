using RimWorld;
using Verse;

namespace Mia
{
    public class GameCondition_LanternFestival : GameCondition
    {
        private const int JoyInterval = 2500;
        private const int LanternInterval = 500;
        private const int LanternsPerInterval = 4;
        private const float JoyGainPerInterval = 0.06f;

        private ThingDef skyLanternDef;
        private bool defChecked;

        public override void Init()
        {
            base.Init();
            CacheLanternDef();
            ApplyJoy();
            SpawnLanterns();
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            int ticks = Find.TickManager.TicksGame;
            if (ticks % JoyInterval == 0)
            {
                ApplyJoy();
            }
            if (ticks % LanternInterval == 0)
            {
                SpawnLanterns();
            }
        }

        private void CacheLanternDef()
        {
            if (defChecked) return;
            defChecked = true;

            if (ModsConfig.IdeologyActive)
            {
                skyLanternDef = DefDatabase<ThingDef>.GetNamedSilentFail("SkyLantern");
            }
        }

        private void SpawnLanterns()
        {
            Map map = SingleMap;
            if (map == null || skyLanternDef == null) return;

            for (int i = 0; i < LanternsPerInterval; i++)
            {
                if (TryFindLanternCell(map, out IntVec3 cell))
                {
                    SkyfallerMaker.SpawnSkyfaller(skyLanternDef, cell, map);
                }
            }
        }

        private static bool TryFindLanternCell(Map map, out IntVec3 cell)
        {
            return CellFinder.TryFindRandomCell(map, c => c.InBounds(map) && !c.Fogged(map), out cell);
        }

        private void ApplyJoy()
        {
            Map map = SingleMap;
            if (map?.mapPawns?.AllPawnsSpawned == null) return;

            var pawns = map.mapPawns.AllPawnsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn pawn = pawns[i];
                if (!IsEligiblePawn(pawn)) continue;

                Need_Joy joy = pawn.needs?.joy;
                if (joy == null) continue;

                joy.GainJoy(JoyGainPerInterval, JoyKindDefOf.Social);
            }
        }

        private static bool IsEligiblePawn(Pawn pawn)
        {
            if (pawn == null || pawn.Dead) return false;
            if (pawn.RaceProps == null || !pawn.RaceProps.Humanlike) return false;
            if (pawn.IsPrisonerOfColony) return true;
            return pawn.Faction == Faction.OfPlayer;
        }
    }
}
