using System;
using System.Collections.Generic;
using InterstellarFramework.Api;
using InterstellarFramework.Planets;
using InterstellarFramework.SystemView;
using InterstellarFramework.Travel;
using InterstellarFramework.Travel.Data;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Rimverse.Travel
{
    public static class FrameworkLink
    {
        private const string HighOrbitDefName = "ISF_HighOrbit";

        private static InterstellarWorldComponent Worlds => Find.World?.GetComponent<InterstellarWorldComponent>();

        public static VoyageStop StopAt(PlanetTile tile)
        {
            InterstellarWorldComponent worlds = Worlds;
            Planet planet = PlanetContext.For(tile);
            if (worlds == null || planet == null || planet.systemIndex < 0 || planet.systemIndex >= worlds.systemDefNames.Count)
            {
                return null;
            }
            return new VoyageStop
            {
                systemDefName = worlds.systemDefNames[planet.systemIndex],
                bodyId = planet.bodyId,
                label = planet.DisplayLabel
            };
        }

        public static bool SameSystem(PlanetTile first, PlanetTile second)
        {
            Planet a = PlanetContext.For(first);
            Planet b = PlanetContext.For(second);
            return a != null && b != null && a.systemIndex == b.systemIndex;
        }

        public static bool IsFrozen(VoyageStop stop)
        {
            InterstellarWorldComponent worlds = Worlds;
            if (worlds == null || stop == null)
            {
                return false;
            }
            int index = worlds.systemDefNames.IndexOf(stop.systemDefName);
            return index >= 0 && worlds.frozenSystemIndexes.Contains(index);
        }

        public static string LastFreezeProblem()
        {
            InterstellarHandover.Report report = InterstellarHandover.Last;
            return report.Froze ? null : report.FreezeRefusal;
        }

        public static PlanetLayer GroundLayerNear(PlanetTile tile)
        {
            return LayerOf(PlanetContext.For(tile), false);
        }

        public static PlanetTile OrbitTileNear(PlanetTile tile)
        {
            Planet planet = PlanetContext.For(tile);
            PlanetLayer orbit = LayerOf(planet, true);
            return orbit == null ? PlanetTile.Invalid : ClosestFreeTile(orbit, tile);
        }

        public static VoyageStop CreateSystem(SeededSystem plan, out string problem)
        {
            problem = null;
            string systemDefName = "RV_System_" + plan.seed;
            SeededWorld landing = plan.LandingWorld;
            InterstellarWorldComponent worlds = Worlds;
            if (worlds == null)
            {
                problem = "Rimverse_NoWorld".Translate();
                return null;
            }
            if (worlds.systemDefNames.Contains(systemDefName))
            {
                return new VoyageStop { systemDefName = systemDefName, label = landing.name };
            }
            string starDefName = "RV_Star_" + plan.seed;
            SystemSpec spec = new SystemSpec()
                .DefName(systemDefName)
                .Named(plan.name)
                .SeedSalt("rimverse" + plan.seed)
                .RootMass(plan.mass)
                .StartsOn(WorldDefName(plan, plan.worlds.IndexOf(landing)))
                .Add(new StarSpec()
                    .DefName(starDefName)
                    .Label(plan.name)
                    .InSystem(systemDefName)
                    .Spectral(plan.spectralLetter)
                    .Mass(plan.mass)
                    .SolarRadii(plan.solarRadii)
                    .TemperatureK(plan.temperatureK)
                    .Luminosity(plan.luminosity)
                    .Tint(new Color(plan.red, plan.green, plan.blue)));
            for (int i = 0; i < plan.worlds.Count; i++)
            {
                SeededWorld world = plan.worlds[i];
                PlanetCompositionDef composition = DefDatabase<PlanetCompositionDef>.GetNamed(CompositionFor(world.kind));
                spec.Add(new PlanetSpec()
                    .DefName(WorldDefName(plan, i))
                    .Label(world.name)
                    .InSystem(systemDefName)
                    .Orbiting(starDefName)
                    .AtDistance(world.distanceAu)
                    .Config(config =>
                    {
                        config.composition = composition;
                        config.radius = world.radius;
                        config.atmosphere = world.atmosphere;
                        config.dayLengthHours = world.dayHours;
                        config.axialTiltDegrees = world.tilt;
                    }));
            }
            BodyResult result = IsfBodyManager.Create(spec);
            if (!result.Ok)
            {
                problem = result.Reason;
                return null;
            }
            return new VoyageStop { systemDefName = systemDefName, label = landing.name };
        }

        public static void Travel(MapParent ship, VoyageStop stop, Action<bool, string> finished)
        {
            LongEventHandler.QueueLongEvent(() =>
            {
                try
                {
                    Depart(ship, stop, finished);
                }
                catch (Exception error)
                {
                    Log.Error("Rimverse: " + error);
                    finished(false, error.Message);
                }
            }, "Rimverse_Jumping", false, null);
        }

        private static void Depart(MapParent ship, VoyageStop stop, Action<bool, string> finished)
        {
            InterstellarWorldComponent worlds = Worlds;
            Planet origin = PlanetContext.For(ship.Tile);
            SystemInstantiation.PlannedSystem plan = PlanFor(worlds, stop);
            if (!plan.Ready)
            {
                finished(false, plan.Refusal.ToString());
                return;
            }
            SystemInstantiation.Commit(worlds, plan, LaunchFlavor.NormalTransit, destination =>
            {
                try
                {
                    Arrive(ship, stop, origin, destination, finished);
                }
                catch (Exception error)
                {
                    Log.Error("Rimverse: " + error);
                    finished(false, error.Message);
                }
            });
        }

        private static void Arrive(MapParent ship, VoyageStop stop, Planet origin, SystemInstantiation.Destination destination, Action<bool, string> finished)
        {
            if (!destination.Ready || destination.Planet == null)
            {
                finished(false, destination.Refusal.ToString());
                return;
            }
            PlanetTile orbit = OrbitTileNear(ColonyTileOn(destination.Planet) ?? destination.ArrivalTile);
            if (!orbit.Valid)
            {
                finished(false, "Rimverse_NoOrbit".Translate(destination.Planet.DisplayLabel));
                return;
            }
            stop.bodyId = destination.Planet.bodyId;
            ship.Tile = orbit;
            Current.Game.CurrentMap = ship.Map;
            CameraJumper.TryHideWorld();
            InterstellarHandover.Arrive(origin, destination.Planet, LaunchFlavor.NormalTransit, true);
            finished(true, null);
        }

        private static SystemInstantiation.PlannedSystem PlanFor(InterstellarWorldComponent worlds, VoyageStop stop)
        {
            SystemDef def = DefDatabase<SystemDef>.GetNamedSilentFail(stop.systemDefName);
            if (def == null || !def.notADestination)
            {
                return SystemInstantiation.Plan(worlds, stop.systemDefName, LaunchFlavor.NormalTransit, stop.bodyId);
            }
            def.notADestination = false;
            try
            {
                return SystemInstantiation.Plan(worlds, stop.systemDefName, LaunchFlavor.NormalTransit, stop.bodyId);
            }
            finally
            {
                def.notADestination = true;
            }
        }

        private static PlanetTile? ColonyTileOn(Planet planet)
        {
            foreach (Map map in Find.Maps)
            {
                if (map.IsPlayerHome && map.Tile.Valid && !map.Tile.LayerDef.isSpace && PlanetContext.For(map.Tile) == planet)
                {
                    return map.Tile;
                }
            }
            return null;
        }

        private static PlanetLayer LayerOf(Planet planet, bool space)
        {
            if (planet == null)
            {
                return null;
            }
            IReadOnlyDictionary<int, PlanetLayer> layers = Find.WorldGrid.PlanetLayers;
            foreach (int id in planet.layerIds)
            {
                if (layers.TryGetValue(id, out PlanetLayer layer) && layer.Def.isSpace == space && layer.Def.defName != HighOrbitDefName && (space || layer.Def.SurfaceTiles))
                {
                    return layer;
                }
            }
            return null;
        }

        private static PlanetTile ClosestFreeTile(PlanetLayer layer, PlanetTile tile)
        {
            Vector3 direction = tile.Layer.GetTileCenter(tile).normalized;
            PlanetTile best = PlanetTile.Invalid;
            float bestDot = float.MinValue;
            for (int i = 0; i < layer.TilesCount; i++)
            {
                PlanetTile candidate = layer.PlanetTileForID(i);
                float dot = Vector3.Dot(direction, layer.GetTileCenter(candidate).normalized);
                if (dot > bestDot && !Find.WorldObjects.AnyWorldObjectAt(candidate))
                {
                    best = candidate;
                    bestDot = dot;
                }
            }
            return best;
        }

        private static string WorldDefName(SeededSystem plan, int index)
        {
            return "RV_World_" + plan.seed + "_" + index;
        }

        private static string CompositionFor(WorldKind kind)
        {
            switch (kind)
            {
                case WorldKind.Icy: return "ISF_Icy";
                case WorldKind.Lava: return "ISF_Lava";
                case WorldKind.GasGiant: return "ISF_GasGiant";
                case WorldKind.IceGiant: return "ISF_IceGiant";
                default: return "ISF_Rocky";
            }
        }
    }
}
