using RimWorld;
using Verse;

namespace Mia
{
    public class IncidentWorker_FireFading : IncidentWorker
    {
        protected override bool CanFireNowSub(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            return map != null && !map.gameConditionManager.ConditionIsActive(GameConditionDef.Named("Mia_FireFading_Darkness"));
        }

        protected override bool TryExecuteWorker(IncidentParms parms)
        {
            Map map = (Map)parms.target;
            IntVec3 loc = IntVec3.Invalid;
            
            // Try to find spot near Home Area first
            if (map.areaManager.Home.TrueCount > 0)
            {
                // Try 10 times to find a valid spot in Home Area
                for (int i = 0; i < 10; i++)
                {
                    IntVec3 center = map.areaManager.Home.ActiveCells.RandomElement();
                    if (CellFinder.TryFindRandomCellNear(center, map, 10, (IntVec3 c) => IsValidSpot(c, map), out loc))
                    {
                        break;
                    }
                }
            }

            // If failed or no Home Area, try near random colonist
            if (!loc.IsValid && map.mapPawns.FreeColonistsSpawnedCount > 0)
            {
                IntVec3 center = map.mapPawns.FreeColonistsSpawned.RandomElement().Position;
                CellFinder.TryFindRandomCellNear(center, map, 20, (IntVec3 c) => IsValidSpot(c, map), out loc);
            }

            // If still failed, fallback to any valid spot on map (rare)
            if (!loc.IsValid)
            {
                CellFinder.TryFindRandomCell(map, (IntVec3 c) => IsValidSpot(c, map), out loc);
            }

            if (!loc.IsValid) return false;

            var fire = ThingMaker.MakeThing(ThingDef.Named("Mia_FadingFire"));
            fire.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(fire, loc, map);

            SendStandardLetter(parms, new TargetInfo(loc, map));
            return true;
        }

        private bool IsValidSpot(IntVec3 c, Map map)
        {
            if (!c.InBounds(map) || !c.Standable(map) || c.Fogged(map)) return false;
            if (c.GetEdifice(map) != null) return false; // No existing buildings
            if (!map.reachability.CanReachColony(c)) return false; // Must be reachable
            
            // Check for 3x3 clearance for 1.5x1.5 building (2x2 occupied)
            // Campfire is 1x1 in code (drawSize 1.5), let's ensure 3x3 empty to be safe and look good
            // Actually ThingDef size is not defined (default 1x1).
            // Let's ensure the cell itself is fully clear.
            
            // Ensure no roof if possible? Campfires can be indoors.
            // Just ensure no other buildings.
            
            return true;
        }
    }
}