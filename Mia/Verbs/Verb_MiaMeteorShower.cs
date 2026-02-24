using System.Linq;
using RimWorld;
using Verse;
using UnityEngine;
namespace Mia
{
    public class Verb_MiaMeteorShower : Verb
    {
        protected override bool TryCastShot()
        {
            if (caster == null || caster.Map == null) return false;
            TriggerMeteorShower(CurrentTarget.Cell, caster.Map);
            return true;
        }
        public static void TriggerMeteorShower(IntVec3 center, Map map)
        {
            if (map == null || !center.InBounds(map)) return;
            int count = 10;
            float radius = 10f;
            var cells = GenRadial.RadialCellsAround(center, radius, true)
                .Where(c => c.InBounds(map) && c.Walkable(map))
                .InRandomOrder()
                .Take(count)
                .ToList();
            if (cells.Count == 0)
            {
                cells.Add(center);
            }
            ThingDef meteorIncoming = ThingDefOf.MeteoriteIncoming;
            foreach (var cell in cells)
            {
                SkyfallerMaker.SpawnSkyfaller(meteorIncoming, cell, map);
            }
            Messages.Message("Mia_Command_HeavenlyPunishment_Message".Translate(), MessageTypeDefOf.PositiveEvent);
        }
        public override bool CanHitTargetFrom(IntVec3 root, LocalTargetInfo targ)
        {
            if (!targ.IsValid) return false;
            if (targ.Cell == root) return true;
            if (caster == null || caster.Map == null) return false;
            float range = verbProps.range;
            return targ.Cell.InBounds(caster.Map) && root.DistanceTo(targ.Cell) <= range;
        }
    }
}
