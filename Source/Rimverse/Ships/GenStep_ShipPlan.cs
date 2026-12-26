using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Rimverse
{
    public class GenStep_ShipPlan : GenStep
    {
        public ShipPlanDef plan;

        public override int SeedPart => 718204519;

        public override void Generate(Map map, GenStepParams parms)
        {
            IntVec3 origin = plan.Origin(map);
            for (int z = 0; z < plan.Height; z++)
            {
                for (int x = 0; x < plan.Width; x++)
                {
                    ShipPlanSymbol symbol = plan.SymbolAt(x, z);
                    if (symbol == null)
                    {
                        continue;
                    }
                    IntVec3 cell = origin + new IntVec3(x, 0, z);
                    map.terrainGrid.SetTerrain(cell, symbol.terrain);
                    if (symbol.conduit)
                    {
                        Place(plan.conduitDef, null, cell, Rot4.North, 1, map);
                    }
                    if (symbol.building != null)
                    {
                        Place(symbol.building, symbol.stuff, cell, Rot4.North, 1, map);
                    }
                    if (symbol.roofed)
                    {
                        map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
                    }
                }
            }
            foreach (ShipPlanThing entry in plan.things)
            {
                Place(entry.def, entry.stuff, plan.ToMap(entry.at, map), entry.rot, entry.count, map);
            }
            MapGenerator.PlayerStartSpot = plan.ToMap(plan.boardingCell, map);
            for (int z = 0; z < plan.Height; z++)
            {
                for (int x = 0; x < plan.Width; x++)
                {
                    ShipPlanSymbol symbol = plan.SymbolAt(x, z);
                    if (symbol != null && symbol.building == null)
                    {
                        IntVec3 cell = origin + new IntVec3(x, 0, z);
                        if (cell.GetEdifice(map) == null)
                        {
                            MapGenerator.rootsToUnfog.Add(cell);
                        }
                    }
                }
            }
        }

        public override void PostMapInitialized(Map map, GenStepParams parms)
        {
            HashSet<Room> done = new HashSet<Room>();
            IntVec3 origin = plan.Origin(map);
            for (int z = 0; z < plan.Height; z++)
            {
                for (int x = 0; x < plan.Width; x++)
                {
                    ShipPlanSymbol symbol = plan.SymbolAt(x, z);
                    if (symbol == null || !symbol.roofed)
                    {
                        continue;
                    }
                    Room room = (origin + new IntVec3(x, 0, z)).GetRoom(map);
                    if (room == null || !done.Add(room) || room.ExposedToSpace)
                    {
                        continue;
                    }
                    room.Temperature = plan.startTemperature;
                    room.Vacuum = 0f;
                }
            }
            foreach (Building building in map.listerBuildings.allBuildingsColonist)
            {
                building.GetComp<CompPowerBattery>()?.SetStoredEnergyPct(1f);
            }
        }

        private static void Place(ThingDef def, ThingDef stuff, IntVec3 cell, Rot4 rot, int count, Map map)
        {
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? stuff ?? GenStuff.DefaultStuffFor(def) : null);
            if (def.category == ThingCategory.Item)
            {
                thing.stackCount = count;
                GenPlace.TryPlaceThing(thing, cell, map, ThingPlaceMode.Direct);
                thing.SetForbidden(false, false);
                return;
            }
            if (def.CanHaveFaction)
            {
                thing.SetFactionDirect(Faction.OfPlayer);
            }
            GenSpawn.Spawn(thing, cell, map, rot);
        }
    }
}
