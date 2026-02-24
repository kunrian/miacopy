using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Mia
{
    public class GameCondition_TerrazineEruption : GameCondition
    {
        private List<Building_SteamGeyser> geysers = new List<Building_SteamGeyser>();

        public override void Init()
        {
            base.Init();
            // Cache geysers on init
            foreach (var thing in SingleMap.listerThings.ThingsOfDef(ThingDefOf.SteamGeyser))
            {
                if (thing is Building_SteamGeyser g)
                {
                    geysers.Add(g);
                }
            }
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            
            // Execute effect every 150 ticks (approx 2.5 seconds) to save perf and create pulses
            if (Find.TickManager.TicksGame % 150 == 0)
            {
                foreach (var geyser in geysers)
                {
                    if (geyser.Spawned && !IsOccupied(geyser))
                    {
                        DoGeyserEffect(geyser);
                    }
                }
            }
        }

        private bool IsOccupied(Building_SteamGeyser geyser)
        {
            // Check if there's a geothermal generator on top
            // Geothermal generator def name is GeothermalGenerator
            var edifice = geyser.Position.GetEdifice(geyser.Map);
            return edifice != null && edifice.def == ThingDefOf.GeothermalGenerator;
        }

        private void DoGeyserEffect(Building_SteamGeyser geyser)
        {
            Map map = geyser.Map;
            IntVec3 pos = geyser.Position;

            // Visual effect is now handled by Harmony Patch in Patch_Building_SteamGeyser_Tick
            // Only handling logic here

            // 2. Affect nearby pawns
            // Radius 4.9 (approx 5 cells)
            foreach (Pawn p in map.mapPawns.AllPawnsSpawned)
            {
                if (p.RaceProps.Humanlike && p.Position.InHorDistOf(pos, 5.9f))
                {
                    // Add/Refresh Hediff
                    var hediff = p.health.hediffSet.GetFirstHediffOfDef(HediffDef.Named("Mia_TerrazineHigh"));
                    if (hediff == null)
                    {
                        hediff = p.health.AddHediff(HediffDef.Named("Mia_TerrazineHigh"));
                        hediff.Severity = 1.0f;
                    }
                    else
                    {
                        hediff.Severity = 1.0f; // Reset duration
                        // Disappears component handles decay, setting severity usually resets decay if configured right?
                        // HediffComp_Disappears checks ticksToDisappear. 
                        // We need to reset the comp.
                        var comp = hediff.TryGetComp<HediffComp_Disappears>();
                        if (comp != null)
                        {
                            // Reflection or public field?
                            // ticksToDisappear is private in base, usually reset by setting severity? No.
                            // Actually, just remove and re-add is safest/easiest.
                            p.health.RemoveHediff(hediff);
                            p.health.AddHediff(HediffDef.Named("Mia_TerrazineHigh"));
                        }
                    }
                }
            }
        }
    }
}