using RimWorld.Planet;
using UnityEngine;
using Verse;
using Vehicles;

namespace Rimverse
{
    public class ShuttleTakeoff : VehicleSkyfaller
    {
        public MapParent destination;
        public IntVec3 landingCell;
        public Rot4 landingRotation;

        protected override void DrawAt(Vector3 drawLoc, bool flip = false)
        {
            launchProtocolDrawPos = vehicle.CompVehicleLauncher.launchProtocol.Draw(RootPos, 0f).drawPos;
        }

        protected override void Tick()
        {
            base.Tick();
            if (vehicle.CompVehicleLauncher.launchProtocol.FinishedAnimation(this))
            {
                LeaveMap();
            }
        }

        protected override void LeaveMap()
        {
            VehiclePawn leaving = vehicle;
            MapParent origin = Map.Parent;
            PlanetTile tile = Map.Tile;
            leaving.CompVehicleLauncher.launchProtocol.Release();
            leaving.EventRegistry[VehicleEventDefOf.AerialVehicleLeftMap].ExecuteEvents();
            base.LeaveMap();
            ShuttleFlight.Launch(leaving, tile, origin, destination, landingCell, landingRotation);
        }

        public override void SpawnSetup(Map map, bool respawningAfterLoad)
        {
            base.SpawnSetup(map, respawningAfterLoad);
            if (!respawningAfterLoad)
            {
                LaunchProtocol protocol = vehicle.CompVehicleLauncher.launchProtocol;
                protocol.Prepare(map, Position, Rotation);
                protocol.OrderProtocol(LaunchProtocol.LaunchType.Takeoff);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref destination, "destination");
            Scribe_Values.Look(ref landingCell, "landingCell");
            Scribe_Values.Look(ref landingRotation, "landingRotation");
        }
    }
}
