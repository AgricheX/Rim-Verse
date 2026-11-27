using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI.Group;

namespace Rimverse
{
    public static class RaidVehicles
    {
        private static readonly string[][] ByTier =
        {
            new string[0],
            new[] { "Rimverse_V_TroopCarrier", "Rimverse_V_LightTank" },
            new[] { "Rimverse_V_TroopCarrier", "Rimverse_V_LightTank", "Rimverse_V_Hovercraft", "Rimverse_V_PlasmaTank" },
            new[] { "Rimverse_V_Hovercraft", "Rimverse_V_PlasmaTank", "Rimverse_V_CombatWalker" },
            new[] { "Rimverse_V_PlasmaTank", "Rimverse_V_CombatWalker", "Rimverse_V_GravWalker" }
        };

        public static int Tier(Civilization c)
        {
            if (c == null || c.lore == LoreKind.Mechanoids || c.tech < TechLevel.Industrial) return 0;
            if (c.stage >= 12 || c.tech >= TechLevel.Ultra) return 4;
            if (c.stage >= 10) return 3;
            if (c.stage >= 9 || c.tech >= TechLevel.Spacer) return 2;
            return c.stage >= 6 ? 1 : 0;
        }

        public static int Count(Civilization c, float power)
        {
            int tier = Tier(c);
            if (tier == 0) return 0;
            int n = Mathf.FloorToInt(power / (60f * tier));
            return Mathf.Clamp(n, 0, 1 + tier / 2);
        }

        public static IEnumerable<VehicleDef> Options(Civilization c)
        {
            foreach (string n in ByTier[Tier(c)])
            {
                VehicleDef d = DefDatabase<VehicleDef>.GetNamedSilentFail(n);
                if (d != null) yield return d;
            }
        }

        public static void Send(Civilization c, Faction faction, Map map, IncidentParms parms, float power)
        {
            if (!RimverseMod.Settings.raidVehicles || map == null || faction == null || SpaceMapUtility.IsSpace(map)) return;
            int n = Count(c, power);
            List<VehicleDef> options = Options(c).ToList();
            if (n <= 0 || options.Count == 0) return;
            IntVec3 near = parms.spawnCenter.IsValid ? parms.spawnCenter : CellFinder.RandomEdgeCell(map);
            List<Pawn> sent = new List<Pawn>();
            for (int i = 0; i < n; i++)
            {
                VehicleDef d = options.RandomElement();
                if (!CellFinder.TryFindRandomCellNear(near, map, 12, x => x.Standable(map) && !x.Fogged(map) && x.InBounds(map) && GenAdj.OccupiedRect(x, Rot4.North, d.Size).ExpandedBy(1).InBounds(map) && GenAdj.OccupiedRect(x, Rot4.North, d.Size).Cells.All(y => y.Standable(map) && y.GetFirstPawn(map) == null), out IntVec3 cell)) continue;
                VehiclePawn v = VehicleSpawner.SpawnVehicleRandomized(d, cell, map, faction, Rot4.North, true);
                if (v != null) sent.Add(v);
            }
            if (sent.Count == 0) return;
            LordMaker.MakeNewLord(faction, new LordJob_ArmoredAssault(faction, LordJob_ArmoredAssault.RaiderPermissions.All), map, sent);
            Messages.Message("Rimverse_MsgRaidVehicles".Translate(c.ShownName, sent.Count), new LookTargets(sent), MessageTypeDefOf.ThreatBig, false);
        }
    }
}
