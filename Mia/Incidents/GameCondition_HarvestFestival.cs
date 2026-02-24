using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class GameCondition_HarvestFestival : GameCondition
    {
        private const int PlantGrowthInterval = 250;
        private const float GrowthAmount = 0.05f;

        public override void GameConditionTick()
        {
            base.GameConditionTick();

            if (Find.TickManager.TicksGame % PlantGrowthInterval == 0)
            {
                DoPlantGrowthBoost();
            }
        }

        public override void Init()
        {
            base.Init();
        }

        public override void End()
        {
            base.End();
        }

        private void DoPlantGrowthBoost()
        {
            if (SingleMap == null) return;
            
            List<Thing> plants = SingleMap.listerThings.ThingsInGroup(ThingRequestGroup.Plant);
            if (plants == null || plants.Count == 0) return;

            // Boost 5% of plants each interval
            int countToBoost = Mathf.Max(1, plants.Count / 20);
            
            for (int i = 0; i < countToBoost; i++)
            {
                Plant p = plants.RandomElement() as Plant;
                if (p != null && p.Growth < 1f && !p.HarvestableNow)
                {
                    p.Growth = Mathf.Min(p.Growth + GrowthAmount, 1f);
                }
            }
        }
    }
}
