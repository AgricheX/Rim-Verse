using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using Rimverse.Travel;
using Verse;
using Vehicles;

namespace Rimverse
{
    public class CompShuttleLauncher : CompVehicleLauncher
    {
        public const float FuelPerFlight = 40f;

        private static readonly IntVec3 SiteSize = new IntVec3(200, 1, 200);

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (!Vehicle.Spawned)
            {
                yield break;
            }
            Command_Action fly = new Command_Action
            {
                defaultLabel = "Rimverse_CommandFly".Translate(),
                defaultDesc = "Rimverse_CommandFlyDesc".Translate(FuelPerFlight.ToString("0")),
                icon = RimverseTextures.Land,
                action = ChooseDestination
            };
            if (!CanLaunchWithCargoCapacity(out string reason))
            {
                fly.Disable(reason);
            }
            else if (Vehicle.CompFueledTravel != null && Vehicle.CompFueledTravel.Fuel < FuelPerFlight)
            {
                fly.Disable("Rimverse_NotEnoughFuel".Translate(FuelPerFlight.ToString("0")));
            }
            else if (Vehicle.Map.Parent is RimverseShip { phase: VoyagePhase.Void })
            {
                fly.Disable("Rimverse_NoFlightInVoid".Translate());
            }
            yield return fly;
        }

        private void ChooseDestination()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            foreach (Map map in Find.Maps)
            {
                if (map != Vehicle.Map && !map.IsPocketMap && FrameworkLink.SameSystem(map.Tile, Vehicle.Map.Tile))
                {
                    Map target = map;
                    options.Add(new FloatMenuOption("Rimverse_FlyTo".Translate(map.Parent.LabelCap), () => ChooseSpot(target)));
                }
            }
            PlanetLayer ground = FrameworkLink.GroundLayerNear(Vehicle.Map.Tile);
            if (ground != null)
            {
                options.Add(new FloatMenuOption("Rimverse_FlyToNewPlace".Translate(), () => FlyToNewPlace(ground)));
                options.Add(new FloatMenuOption("Rimverse_FlyToChosenPlace".Translate(), () => ChooseTile(ground)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void FlyToNewPlace(PlanetLayer ground)
        {
            PlanetTile tile = TileFinder.RandomSettlementTileFor(ground, Faction.OfPlayer, true);
            if (!TileFinder.IsValidTileForNewSettlement(tile))
            {
                Messages.Message("Rimverse_NoLandingPlace".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            OpenSite(tile);
        }

        private void ChooseTile(PlanetLayer ground)
        {
            CameraJumper.TryShowWorld();
            Find.WorldSelector.ClearSelection();
            Find.WorldSelector.SelectedLayer = ground;
            Find.WorldTargeter.BeginTargeting(target => AcceptTile(target, ground), true, TexData.TargeterMouseAttachment, showCancelButton: true);
        }

        private bool AcceptTile(GlobalTargetInfo target, PlanetLayer ground)
        {
            if (!target.IsValid || target.Tile.Layer != ground || !TileFinder.IsValidTileForNewSettlement(target.Tile))
            {
                Messages.Message("Rimverse_CannotLandThere".Translate(), MessageTypeDefOf.RejectInput, false);
                return false;
            }
            OpenSite(target.Tile);
            return true;
        }

        private void OpenSite(PlanetTile tile)
        {
            LongEventHandler.QueueLongEvent(() =>
            {
                Map map = GetOrGenerateMapUtility.GetOrGenerateMap(tile, SiteSize, RimverseDefOf.RV_LandingSite);
                map.Parent.SetFaction(Faction.OfPlayer);
                LongEventHandler.ExecuteWhenFinished(() => ChooseSpot(map));
            }, "GeneratingMap", false, null);
        }

        private void ChooseSpot(Map map)
        {
            CameraJumper.TryJump(map.Center, map);
            LandingTargeter.Instance.BeginTargetingAndFocusMap(Vehicle, map, (cell, rotation) => TakeOff(map.Parent, cell.Cell, rotation), target => LandingRules.Open(target.Cell, map), null, TexData.TargeterMouseAttachment, true);
        }

        private void TakeOff(MapParent destination, IntVec3 cell, Rot4 rotation)
        {
            if (!Vehicle.Spawned || !CanLaunchWithCargoCapacity(out _))
            {
                Messages.Message("Rimverse_CannotTakeOff".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            Vehicle.CompFueledTravel?.ConsumeFuel(FuelPerFlight);
            inFlight = true;
            launchProtocol.OrderProtocol(LaunchProtocol.LaunchType.Takeoff);
            ShuttleTakeoff takeoff = (ShuttleTakeoff)VehicleSkyfallerMaker.MakeSkyfaller(RimverseDefOf.RV_ShuttleTakeoff, Vehicle);
            takeoff.destination = destination;
            takeoff.landingCell = cell;
            takeoff.landingRotation = rotation;
            GenSpawn.Spawn(takeoff, Vehicle.Position, Vehicle.Map, launchProtocol.CurAnimationProperties.forcedRotation ?? Vehicle.Rotation);
            Vehicle.EventRegistry[VehicleEventDefOf.AerialVehicleLaunch].ExecuteEvents();
        }
    }
}
