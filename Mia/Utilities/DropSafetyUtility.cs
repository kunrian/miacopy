using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Mia
{
    public static class DropSafetyUtility
    {
        private const int PreferredDistanceFromHome = 10;
        private const int PreferredMaxDistanceFromHome = 14;

        public static IntVec3 GetSafeDropCenter(Map map)
        {
            if (map == null)
            {
                return IntVec3.Invalid;
            }

            Area_Home home = map.areaManager?.Home;
            if (TryFindDropCenterInHomeDistanceBand(map, home, PreferredDistanceFromHome, PreferredDistanceFromHome, out IntVec3 cell))
            {
                return cell;
            }

            if (TryFindDropCenterInHomeDistanceBand(map, home, PreferredDistanceFromHome, PreferredMaxDistanceFromHome, out cell))
            {
                return cell;
            }

            if (CellFinder.TryFindRandomCell(map, c => IsSafeDropCenter(c, map) && !IsInHomeArea(c, map), out cell))
            {
                return cell;
            }

            return DropCellFinder.TradeDropSpot(map);
        }

        public static IntVec3 GetSafeDropCenter(Map map, IntVec3 preferredCenter)
        {
            if (map == null)
            {
                return IntVec3.Invalid;
            }

            return GetSafeDropCenter(map);
        }

        private static bool TryFindDropCenterInHomeDistanceBand(Map map, Area_Home home, int minDistance, int maxDistance, out IntVec3 cell)
        {
            cell = IntVec3.Invalid;
            if (map == null || home == null || !home.ActiveCells.Any())
            {
                return false;
            }

            if (maxDistance < minDistance)
            {
                maxDistance = minDistance;
            }

            return CellFinder.TryFindRandomCell(map, c =>
                !IsInHomeArea(c, map) &&
                IsOutsideHomeDistanceBand(c, map, home, minDistance, maxDistance) &&
                IsSafeDropCenter(c, map), out cell);
        }

        private static bool IsInHomeArea(IntVec3 cell, Map map)
        {
            Area_Home home = map?.areaManager?.Home;
            return home != null && home[cell];
        }

        private static bool IsOutsideHomeDistanceBand(IntVec3 cell, Map map, Area_Home home, int minDistance, int maxDistance)
        {
            if (home == null)
            {
                return false;
            }

            if (minDistance > 0 && HasHomeCellWithinRadius(cell, map, home, minDistance - 1))
            {
                return false;
            }

            return HasHomeCellWithinRadius(cell, map, home, maxDistance);
        }

        private static bool HasHomeCellWithinRadius(IntVec3 center, Map map, Area_Home home, int radius)
        {
            if (home == null || radius < 0)
            {
                return false;
            }

            int count = GenRadial.NumCellsInRadius(radius);
            for (int i = 0; i < count; i++)
            {
                IntVec3 cell = center + GenRadial.RadialPattern[i];
                if (!cell.InBounds(map))
                {
                    continue;
                }

                if (home[cell])
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsSafeDropCenter(IntVec3 cell, Map map)
        {
            if (!cell.InBounds(map) || cell.Fogged(map))
            {
                return false;
            }

            if (cell.Roofed(map))
            {
                return false;
            }

            List<Thing> things = cell.GetThingList(map);
            for (int i = 0; i < things.Count; i++)
            {
                if (things[i] is Building)
                {
                    return false;
                }
            }

            return DropCellFinder.IsGoodDropSpot(cell, map, false, false, false);
        }
    }
}
