using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Rimverse.Travel;
using Verse;
using Vehicles;

namespace Rimverse.Testing
{
    public static class StageTests
    {
        public const int ChargeTicks = GenDate.TicksPerHour * 2;
        public const float VoidDays = 3f;

        private static readonly IntVec3 ShipMapSize = new IntVec3(150, 1, 150);

        public static RimverseShip Ship
        {
            get
            {
                List<MapParent> parents = Find.WorldObjects.MapParents;
                for (int i = 0; i < parents.Count; i++)
                {
                    if (parents[i] is RimverseShip ship)
                    {
                        return ship;
                    }
                }
                return null;
            }
        }

        public static void OpenWindow()
        {
            Find.MainTabsRoot.SetCurrentTab(DefDatabase<MainButtonDef>.GetNamed("RV_StageTests"));
        }

        public static void CreateShip()
        {
            Map colony = Find.CurrentMap;
            if (colony == null || !colony.Tile.Valid || colony.Tile.LayerDef.isSpace)
            {
                Reject("Rimverse_NeedColonyMap".Translate());
                return;
            }
            PlanetTile orbit = FrameworkLink.OrbitTileNear(colony.Tile);
            if (!orbit.Valid)
            {
                Reject("Rimverse_NoOrbit".Translate(colony.Parent.LabelCap));
                return;
            }
            VoyageStop home = FrameworkLink.StopAt(colony.Tile);
            LongEventHandler.QueueLongEvent(() =>
            {
                RimverseShip ship = (RimverseShip)WorldObjectMaker.MakeWorldObject(RimverseDefOf.RV_ShipInOrbit);
                ship.Tile = orbit;
                ship.SetFaction(Faction.OfPlayer);
                ship.Name = "Rimverse_ShipName".Translate();
                ship.home = home;
                ship.Remember(home);
                Find.WorldObjects.Add(ship);
                Map map = GetOrGenerateMapUtility.GetOrGenerateMap(orbit, ShipMapSize, RimverseDefOf.RV_ShipInOrbit);
                LongEventHandler.ExecuteWhenFinished(() =>
                {
                    CameraJumper.TryJump(map.Center, map);
                    Messages.Message("Rimverse_ShipReady".Translate(), MessageTypeDefOf.PositiveEvent, false);
                });
            }, "GeneratingMap", false, null);
        }

        public static void BoardSelected(RimverseShip ship)
        {
            List<Pawn> crew = Find.Selector.SelectedPawns.Where(pawn => pawn.IsFreeColonist && pawn.Spawned && pawn.Map != ship.Map).ToList();
            if (crew.Count == 0)
            {
                Reject("Rimverse_SelectColonists".Translate());
                return;
            }
            IntVec3 center = RimverseDefOf.RV_Pioneer.ToMap(RimverseDefOf.RV_Pioneer.boardingCell, ship.Map);
            foreach (Pawn pawn in crew)
            {
                pawn.teleporting = true;
                pawn.ExitMap(false, Rot4.Invalid);
                pawn.teleporting = false;
                IntVec3 cell = CellFinder.RandomClosewalkCellNear(center, ship.Map, 4);
                GenSpawn.Spawn(pawn, cell, ship.Map);
                pawn.Notify_Teleported();
            }
            Find.GameEnder.CheckOrUpdateGameOver();
            CameraJumper.TryJump(center, ship.Map);
        }

        public static void Travel(RimverseShip ship, VoyageStop stop, bool slow)
        {
            AcceptanceReport report = ship.BeginVoyage(stop, ChargeTicks, slow, VoidDays);
            if (!report.Accepted)
            {
                Reject(report.Reason);
            }
        }

        public static void TravelToSeed(RimverseShip ship, uint seed, bool slow)
        {
            AcceptanceReport report = ship.CanTravel();
            if (!report.Accepted)
            {
                Reject(report.Reason);
                return;
            }
            VoyageStop stop = FrameworkLink.CreateSystem(SeededSystem.Generate(seed), out string problem);
            if (stop == null)
            {
                Reject("Rimverse_SystemRefused".Translate(problem));
                return;
            }
            Travel(ship, ship.visited.Find(known => known.systemDefName == stop.systemDefName) ?? stop, slow);
        }

        public static void SpawnVehicle(VehicleDef def)
        {
            Map map = Find.CurrentMap;
            if (map == null)
            {
                Reject("Rimverse_NeedMap".Translate());
                return;
            }
            VehiclePawn vehicle = VehicleSpawner.GenerateVehicle(new VehicleGenerationRequest(def, Faction.OfPlayer));
            if (!TryFindVehicleSpot(vehicle, map, out IntVec3 cell))
            {
                vehicle.Destroy();
                Reject("Rimverse_NoSpaceForVehicle".Translate());
                return;
            }
            vehicle.CompFueledTravel?.Refuel(vehicle.CompFueledTravel.FuelCapacity);
            GenSpawn.Spawn(vehicle, cell, map, Rot4.North);
            CameraJumper.TryJumpAndSelect(vehicle);
        }

        private static bool TryFindVehicleSpot(VehiclePawn vehicle, Map map, out IntVec3 cell)
        {
            if (map.Parent is RimverseShip)
            {
                foreach (IntVec2 pad in RimverseDefOf.RV_Pioneer.pads)
                {
                    cell = RimverseDefOf.RV_Pioneer.ToMap(pad, map);
                    if (LandingRules.Clear(vehicle, map, cell, Rot4.North))
                    {
                        return true;
                    }
                }
            }
            Pawn near = Find.Selector.SelectedPawns.FirstOrDefault(pawn => pawn.Map == map) ?? map.mapPawns.FreeColonistsSpawned.FirstOrDefault();
            return LandingRules.TryFindNear(vehicle, map, near?.Position ?? map.Center, Rot4.North, out cell);
        }

        private static void Reject(string reason)
        {
            Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
        }
    }
}
