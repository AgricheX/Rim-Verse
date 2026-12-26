using RimWorld;
using Verse;
using Vehicles;

namespace Rimverse
{
    [DefOf]
    public static class RimverseDefOf
    {
        public static WorldObjectDef RV_ShipInOrbit;
        public static WorldObjectDef RV_LandingSite;
        public static WorldObjectDef RV_ShuttleFlight;
        public static ThingDef RV_CommandBridge;
        public static ThingDef RV_WarpDrive;
        public static ThingDef RV_ShuttleTakeoff;
        public static VehicleDef RV_ExplorerRover;
        public static VehicleDef RV_LandingShuttle;
        public static ShipPlanDef RV_Pioneer;

        static RimverseDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(RimverseDefOf));
        }
    }
}
