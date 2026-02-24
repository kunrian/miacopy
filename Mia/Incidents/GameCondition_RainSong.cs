using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Mia
{
    public class GameCondition_RainSong : GameCondition
    {
        private const int WeatherCheckInterval = 250;
        private const int MoodCheckInterval = 2500;

        public override void Init()
        {
            base.Init();
            EnforceWeather();
            ApplyMood();
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            int ticksNow = Find.TickManager.TicksGame;
            if (ticksNow % WeatherCheckInterval == 0)
            {
                EnforceWeather();
            }
            if (ticksNow % MoodCheckInterval == 0)
            {
                ApplyMood();
            }
        }

        private void EnforceWeather()
        {
            Map map = SingleMap;
            if (map?.weatherManager == null) return;

            WeatherDef weather = DefDatabase<WeatherDef>.GetNamedSilentFail("RainyThunderstorm")
                ?? DefDatabase<WeatherDef>.GetNamedSilentFail("Rain");
            if (weather == null) return;

            if (map.weatherManager.curWeather != weather)
            {
                map.weatherManager.TransitionTo(weather);
            }
        }

        private void ApplyMood()
        {
            Map map = SingleMap;
            if (map?.mapPawns?.FreeColonistsSpawned == null) return;
            ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("Mia_RainSongMood");
            if (thought == null) return;

            bool isRaining = map.weatherManager?.curWeather != null && map.weatherManager.curWeather.rainRate > 0.01f;
            List<Pawn> pawns = map.mapPawns.FreeColonistsSpawned;
            for (int i = 0; i < pawns.Count; i++)
            {
                Pawn p = pawns[i];
                if (p == null || p.Dead || p.Downed) continue;
                if (p.needs?.mood?.thoughts?.memories == null) continue;

                bool outdoors = p.Spawned && !p.Position.Roofed(map);
                if (outdoors && isRaining)
                {
                    p.needs.mood.thoughts.memories.RemoveMemoriesOfDef(thought);
                    p.needs.mood.thoughts.memories.TryGainMemory(thought);
                }
                else
                {
                    p.needs.mood.thoughts.memories.RemoveMemoriesOfDef(thought);
                }
            }
        }
    }
}
