using System.Collections.Generic;
using RimWorld.Planet;
using Verse;
using Vehicles;

namespace Rimverse
{
    public static class ShuttleTraffic
    {
        public static IEnumerable<ShuttleFlight> Flights
        {
            get
            {
                List<WorldObject> all = Find.WorldObjects.AllWorldObjects;
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] is ShuttleFlight flight)
                    {
                        yield return flight;
                    }
                }
            }
        }

        public static bool AnyInFlight()
        {
            foreach (ShuttleFlight _ in Flights)
            {
                return true;
            }
            foreach (Map map in Find.Maps)
            {
                if (AnySkyfallerOn(map))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool AnyHeadedTo(MapParent destination)
        {
            foreach (ShuttleFlight flight in Flights)
            {
                if (flight.destination == destination)
                {
                    return true;
                }
            }
            foreach (Map map in Find.Maps)
            {
                foreach (Thing thing in map.listerThings.ThingsOfDef(RimverseDefOf.RV_ShuttleTakeoff))
                {
                    if (thing is ShuttleTakeoff takeoff && takeoff.destination == destination)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool AnySkyfallerOn(Map map)
        {
            if (map.listerThings.ThingsOfDef(RimverseDefOf.RV_ShuttleTakeoff).Count > 0)
            {
                return true;
            }
            ThingDef incoming = RimverseDefOf.RV_LandingShuttle.GetCompProperties<CompProperties_VehicleLauncher>()?.skyfallerIncoming;
            return incoming != null && map.listerThings.ThingsOfDef(incoming).Count > 0;
        }
    }
}
