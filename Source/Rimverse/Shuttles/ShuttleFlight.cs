using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Rimverse.Travel;
using Verse;
using Vehicles;

namespace Rimverse
{
    public class ShuttleFlight : WorldObject, IThingHolderTickable
    {
        private const int FlightTicks = GenDate.TicksPerHour;

        public MapParent origin;
        public MapParent destination;
        public IntVec3 landingCell;
        public Rot4 landingRotation;
        public int arrivalTick;

        private ThingOwner<VehiclePawn> cargo;
        private bool warned;

        public ShuttleFlight()
        {
            cargo = new ThingOwner<VehiclePawn>(this, false, LookMode.Deep);
        }

        public bool ShouldTickContents => false;

        public VehiclePawn Vehicle => cargo.Count > 0 ? cargo[0] : null;

        public override string Label => Vehicle?.LabelShortCap ?? base.Label;

        public static void Launch(VehiclePawn vehicle, PlanetTile tile, MapParent origin, MapParent destination, IntVec3 cell, Rot4 rotation)
        {
            ShuttleFlight flight = (ShuttleFlight)WorldObjectMaker.MakeWorldObject(RimverseDefOf.RV_ShuttleFlight);
            flight.Tile = tile;
            flight.SetFaction(vehicle.Faction);
            flight.origin = origin;
            flight.destination = destination;
            flight.landingCell = cell;
            flight.landingRotation = rotation;
            flight.arrivalTick = Find.TickManager.TicksGame + FlightTicks;
            flight.cargo.TryAddOrTransfer(vehicle, false);
            Find.WorldObjects.Add(flight);
        }

        public bool CarriesFreeColonist()
        {
            VehiclePawn vehicle = Vehicle;
            if (vehicle == null)
            {
                return false;
            }
            foreach (Pawn pawn in vehicle.AllPawnsAboard)
            {
                if (pawn.IsFreeColonist)
                {
                    return true;
                }
            }
            return false;
        }

        protected override void Tick()
        {
            base.Tick();
            if (Find.TickManager.TicksGame >= arrivalTick)
            {
                TryLand();
            }
        }

        private void TryLand()
        {
            VehiclePawn vehicle = Vehicle;
            if (vehicle == null)
            {
                Destroy();
                return;
            }
            MapParent target = Landable(destination) ? destination : Landable(origin) ? origin : null;
            if (target == null || !TryFindSpot(vehicle, target.Map, out IntVec3 cell, out Rot4 rotation))
            {
                arrivalTick = Find.TickManager.TicksGame + GenDate.TicksPerHour;
                if (!warned)
                {
                    warned = true;
                    Messages.Message("Rimverse_ShuttleWaiting".Translate(vehicle.LabelShortCap), MessageTypeDefOf.NegativeEvent, false);
                }
                return;
            }
            cargo.Remove(vehicle);
            VehicleSkyfaller_Arriving landing = (VehicleSkyfaller_Arriving)VehicleSkyfallerMaker.MakeSkyfaller(vehicle.CompVehicleLauncher.Props.skyfallerIncoming, vehicle);
            GenSpawn.Spawn(landing, cell, target.Map, rotation);
            Messages.Message("Rimverse_ShuttleArriving".Translate(vehicle.LabelShortCap, target.LabelCap), landing, MessageTypeDefOf.PositiveEvent, false);
            Destroy();
        }

        private bool Landable(MapParent parent)
        {
            return parent != null && !parent.Destroyed && parent.HasMap && FrameworkLink.SameSystem(parent.Tile, Tile);
        }

        private bool TryFindSpot(VehiclePawn vehicle, Map map, out IntVec3 cell, out Rot4 rotation)
        {
            rotation = landingRotation.IsValid ? landingRotation : Rot4.North;
            IntVec3 center = map.Parent == destination && landingCell.InBounds(map) ? landingCell : map.Center;
            return LandingRules.TryFindNear(vehicle, map, center, rotation, out cell);
        }

        public ThingOwner GetDirectlyHeldThings()
        {
            return cargo;
        }

        public void GetChildHolders(List<IThingHolder> outChildren)
        {
            ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, cargo);
        }

        public override string GetInspectString()
        {
            int left = System.Math.Max(0, arrivalTick - Find.TickManager.TicksGame);
            return "Rimverse_ShuttleEnRoute".Translate(destination?.LabelCap ?? "?", left.ToStringTicksToPeriod());
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Deep.Look(ref cargo, "cargo", this);
            Scribe_References.Look(ref origin, "origin");
            Scribe_References.Look(ref destination, "destination");
            Scribe_Values.Look(ref landingCell, "landingCell");
            Scribe_Values.Look(ref landingRotation, "landingRotation");
            Scribe_Values.Look(ref arrivalTick, "arrivalTick", 0);
        }
    }
}
