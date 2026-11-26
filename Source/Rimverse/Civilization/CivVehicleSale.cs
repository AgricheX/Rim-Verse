using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Rimverse
{
    public static class CivVehicleSale
    {
        public static bool Sells(Civilization c) => c != null && !c.Hostile && !c.NoDiplomacy && c.tech >= TechLevel.Industrial && c.stage >= 6;

        public static IEnumerable<VehicleDef> Offered(Civilization c)
        {
            foreach (VehicleDef d in DefDatabase<VehicleDef>.AllDefsListForReading)
            {
                if (!d.defName.StartsWith("Rimverse_V_") || d.techLevel > c.tech) continue;
                if (d.type == VehicleType.Air && c.stage < 9) continue;
                if (d.vehicleCategory == VehicleCategory.Combat && c.playerState < DiploState.Peace) continue;
                if (d.vehicleCategory == VehicleCategory.Combat && c.playerState < DiploState.TradeAgreement && d.techLevel >= TechLevel.Spacer) continue;
                yield return d;
            }
        }

        public static int Price(Civilization c, VehicleDef d, ThingDef currency)
        {
            float silver = d.BaseMarketValue * (1f + CivDiplomacy.Tariff(c.playerState));
            float unit = Mathf.Max(0.01f, currency.BaseMarketValue);
            return Mathf.CeilToInt(silver / unit * (1f + Currencies.Fee(c, currency)));
        }

        public static void OpenMenu(Civilization c, Map map)
        {
            ThingDef cur = Currencies.Preferred(c);
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            foreach (VehicleDef d in Offered(c).OrderBy(x => x.BaseMarketValue).Take(16))
            {
                VehicleDef def = d;
                ThingDef pay = ColonyUtility.CountOnMap(map, x => x == cur) >= Price(c, d, cur) ? cur : ThingDefOf.Silver;
                int price = Price(c, d, pay);
                bool can = ColonyUtility.CountOnMap(map, x => x == pay) >= price;
                string label = "Rimverse_VehicleSaleOption".Translate(d.LabelCap, price, pay.label);
                opts.Add(new FloatMenuOption(can ? label : label + " (" + "Rimverse_VehicleSaleNoMoney".Translate(pay.label) + ")", can ? () => Buy(c, map, def, pay, price) : (System.Action)null));
            }
            if (opts.Count == 0) opts.Add(new FloatMenuOption("Rimverse_VehicleSaleNone".Translate(), null));
            Find.WindowStack.Add(new FloatMenu(opts));
        }

        public static void Buy(Civilization c, Map map, VehicleDef d, ThingDef currency, int price)
        {
            IntVec3 drop = DropCellFinder.TradeDropSpot(map);
            if (!CellFinder.TryFindRandomCellNear(drop, map, 15, x => GenAdj.OccupiedRect(x, Rot4.North, d.Size).Cells.All(y => y.InBounds(map) && y.Standable(map) && y.GetFirstPawn(map) == null && y.GetFirstBuilding(map) == null), out IntVec3 cell))
            {
                Messages.Message("Rimverse_VehicleSaleNoRoom".Translate(), MessageTypeDefOf.RejectInput, false);
                return;
            }
            if (!ColonyUtility.Consume(map, x => x == currency, price)) return;
            VehiclePawn v = VehicleSpawner.SpawnVehicleRandomized(d, cell, map, Faction.OfPlayer, Rot4.North, false);
            GameComponent_Civilizations.Instance?.ChangePlayerOpinion(c, 1f);
            GameComponent_RimverseBank.Instance?.Shift(c, "Rimverse_Vehicles", -0.05f);
            Messages.Message("Rimverse_VehicleSaleDone".Translate(d.LabelCap, c.ShownName), v, MessageTypeDefOf.PositiveEvent, false);
        }
    }
}
