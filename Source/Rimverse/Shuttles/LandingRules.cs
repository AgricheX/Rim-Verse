using RimWorld;
using Verse;
using Vehicles;

namespace Rimverse
{
    public static class LandingRules
    {
        public static bool Clear(VehiclePawn vehicle, Map map, IntVec3 cell, Rot4 rotation)
        {
            foreach (IntVec3 occupied in GenAdj.OccupiedRect(cell, rotation, vehicle.VehicleDef.Size))
            {
                if (!Open(occupied, map))
                {
                    return false;
                }
            }
            return !MapHelper.NonStandableOrVehicleBlocked(vehicle, map, cell, rotation);
        }

        public static bool Open(IntVec3 cell, Map map)
        {
            return cell.InBounds(map) && !cell.Roofed(map) && !cell.Fogged(map) && cell.GetTerrain(map) != TerrainDefOf.Space;
        }

        public static bool TryFindNear(VehiclePawn vehicle, Map map, IntVec3 center, Rot4 rotation, out IntVec3 cell)
        {
            foreach (IntVec3 candidate in GenRadial.RadialCellsAround(center, 40f, true))
            {
                if (candidate.InBounds(map) && Clear(vehicle, map, candidate, rotation))
                {
                    cell = candidate;
                    return true;
                }
            }
            cell = IntVec3.Invalid;
            return false;
        }
    }
}
