using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public class ShipPlanSymbol
    {
        public string symbol;
        public TerrainDef terrain;
        public ThingDef building;
        public ThingDef stuff;
        public bool roofed;
        public bool conduit;
    }

    public class ShipPlanThing
    {
        public ThingDef def;
        public ThingDef stuff;
        public IntVec2 at;
        public Rot4 rot = Rot4.North;
        public int count = 1;
    }

    public class ShipPlanDef : Def
    {
        public List<string> rows = new List<string>();
        public List<ShipPlanSymbol> symbols = new List<ShipPlanSymbol>();
        public List<ShipPlanThing> things = new List<ShipPlanThing>();
        public List<IntVec2> pads = new List<IntVec2>();
        public IntVec2 boardingCell;
        public ThingDef conduitDef;
        public float startTemperature = 21f;

        private Dictionary<char, ShipPlanSymbol> lookup;

        public int Width => rows[0].Length;

        public int Height => rows.Count;

        public ShipPlanSymbol SymbolAt(int x, int z)
        {
            if (lookup == null)
            {
                lookup = new Dictionary<char, ShipPlanSymbol>();
                foreach (ShipPlanSymbol entry in symbols)
                {
                    lookup[entry.symbol[0]] = entry;
                }
            }
            char key = rows[Height - 1 - z][x];
            return lookup.TryGetValue(key, out ShipPlanSymbol found) ? found : null;
        }

        public IntVec3 Origin(Map map)
        {
            return new IntVec3((map.Size.x - Width) / 2, 0, (map.Size.z - Height) / 2);
        }

        public IntVec3 ToMap(IntVec2 local, Map map)
        {
            return Origin(map) + new IntVec3(local.x, 0, local.z);
        }

        public override IEnumerable<string> ConfigErrors()
        {
            foreach (string error in base.ConfigErrors())
            {
                yield return error;
            }
            if (rows.NullOrEmpty())
            {
                yield return "has no rows";
                yield break;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Length != Width)
                {
                    yield return $"row {i} is {rows[i].Length} cells wide, expected {Width}";
                }
            }
        }
    }
}
