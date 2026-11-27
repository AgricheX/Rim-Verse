using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public abstract class ITab_ShipPanel : ITab
    {
        protected static readonly Vector2 PanelSize = new Vector2(420f, 480f);
        private Vector2 scroll;
        private float height = 400f;

        protected ITab_ShipPanel()
        {
            size = PanelSize;
        }

        protected RimverseShip SelShip => SelThing?.TryGetComp<CompShipPart>()?.Ship;

        public override bool IsVisible => SelShip != null;

        protected abstract void Fill(Listing_Standard l, RimverseShip ship);

        protected override void FillTab()
        {
            RimverseShip ship = SelShip;
            if (ship == null) return;
            Rect outer = new Rect(0f, 0f, PanelSize.x, PanelSize.y).ContractedBy(12f);
            Rect view = new Rect(0f, 0f, outer.width - 16f, height);
            Widgets.BeginScrollView(outer, ref scroll, view);
            Listing_Standard l = new Listing_Standard();
            l.Begin(view);
            Text.Font = GameFont.Medium;
            l.Label(ship.Label + ": " + labelKey.Translate());
            Text.Font = GameFont.Small;
            l.GapLine();
            Fill(l, ship);
            l.End();
            height = l.CurHeight + 20f;
            Widgets.EndScrollView();
        }
    }

    public class ITab_ShipTravel : ITab_ShipPanel
    {
        public ITab_ShipTravel()
        {
            labelKey = "Rimverse_TabTravel";
        }

        protected override void Fill(Listing_Standard l, RimverseShip ship)
        {
            MapComponent_ShipLocation loc = MapComponent_ShipLocation.For(ship.map);
            StarSystemData sys = loc?.System;
            l.Label("Rimverse_PanelSystem".Translate(sys?.name ?? "?"));
            if (loc != null && loc.Body != null) l.Label("Rimverse_PanelBody".Translate(loc.Body.name, loc.OnSurface ? "Rimverse_PanelSurface".Translate() : "Rimverse_PanelOrbit".Translate()));
            if (loc != null && loc.Traveling)
            {
                int left = Mathf.Max(0, loc.arriveTick - Find.TickManager.TicksGame);
                string dest = loc.Warping ? GameComponent_Universe.Instance?.GetSystem(StarSystemId.FromKey(loc.destinationSystemKey))?.name ?? "?" : sys?.bodies.FirstOrDefault(b => b.index == loc.destinationBody)?.name ?? "?";
                l.Label("Rimverse_PanelTraveling".Translate(dest, loc.Progress.ToStringPercent(), left.ToStringTicksToPeriod()));
                if (loc.Warping) l.Label("Rimverse_PanelWarpMode".Translate(("Rimverse_Interstellar_" + loc.travelMode).Translate()));
            }
            else l.Label("Rimverse_PanelIdle".Translate());
            l.GapLine();
            l.Label("Rimverse_ShipFuel".Translate(ShipLaunchUtility.FuelAvailable(ship).ToString("0"), ship.fuelCapacity.ToString("0")));
            l.Label("Rimverse_ShipThrust".Translate() + ": " + ship.thrust.ToString("0"));
            l.Label("Rimverse_ShipMass".Translate() + ": " + ship.mass.ToString("0.#") + " t");
            if (ship.warpRangeLy > 0)
            {
                l.Label("Rimverse_PanelWarpRange".Translate(ship.warpRangeLy, ship.warpMaxMass.ToString("0"), ship.warpCapacity.ToString("0")));
                int ready = ship.state.lastWarpTick + ship.warpCooldownHours * RimverseUnits.TicksPerHour - Find.TickManager.TicksGame;
                l.Label(ready > 0 ? "Rimverse_PanelWarpCooling".Translate(ready.ToStringTicksToPeriod()) : "Rimverse_PanelWarpReady".Translate());
                if (ship.warpMaxMass > 0f && ship.mass > ship.warpMaxMass)
                {
                    GUI.color = ColorLibrary.RedReadable;
                    l.Label("Rimverse_PanelWarpTooHeavy".Translate());
                    GUI.color = Color.white;
                }
            }
            else l.Label("Rimverse_PanelNoWarp".Translate());
            ShipCrewUtility.PilotAndCopilot(ship, out Pawn pilot, out Pawn copilot);
            l.Label("Rimverse_ShipPilot".Translate(pilot != null ? pilot.LabelShort + " (" + ShipCrewUtility.PilotLevel(pilot).ToString("0.#") + ")" : ship.aiPilotLevel > 0f ? "Rimverse_AIHelm".Translate().ToString() : "-", copilot != null ? copilot.LabelShort : "-"));
            l.Gap();
            if (l.ButtonText("Rimverse_PanelOpenSystemMap".Translate())) Find.WindowStack.Add(new Window_SystemMap(ship.map));
        }
    }

    public class ITab_ShipSensors : ITab_ShipPanel
    {
        public ITab_ShipSensors()
        {
            labelKey = "Rimverse_TabSensors";
        }

        protected override void Fill(Listing_Standard l, RimverseShip ship)
        {
            l.Label("Rimverse_ShipSignature".Translate(ship.Signature.ToStringPercent()));
            if (GameComponent_Visibility.Instance != null) l.Label("Rimverse_VisibilityTotal".Translate(GameComponent_Visibility.Instance.lastTotal.ToString("N0")));
            l.Label("Rimverse_PanelSensors".Translate(ship.CountRole(ShipPartRole.Sensor, true), ship.CountRole(ShipPartRole.SignatureDetector, true), ship.CountRole(ShipPartRole.ProbeLauncher, true)));
            l.Label("Rimverse_PanelSensitivity".Translate(ship.sensorSensitivity > 0f ? ship.sensorSensitivity.ToString("0.##") : "-"));
            if (ship.HasRole(ShipPartRole.Cloak)) l.Label("Rimverse_PanelCloak".Translate());
            l.GapLine();
            MapComponent_ShipLocation loc = MapComponent_ShipLocation.For(ship.map);
            string key = loc?.systemKey;
            GameComponent_Civilizations gc = GameComponent_Civilizations.Instance;
            if (gc != null && !key.NullOrEmpty())
            {
                Civilization owner = gc.OwnerOf(StarSystemId.FromKey(key));
                l.Label("Rimverse_PanelOwner".Translate(owner != null ? owner.ShownName : "Rimverse_PanelNoOwner".Translate().ToString()));
                int fleets = gc.fleets.Count(f => f.systemKey == key && !f.Moving);
                int incoming = gc.fleets.Count(f => f.Moving && f.destKey == key);
                l.Label("Rimverse_PanelFleets".Translate(fleets, incoming));
                if (OrbitalSiege.Besieged(key))
                {
                    GUI.color = ColorLibrary.RedReadable;
                    l.Label("Rimverse_PanelSiege".Translate());
                    GUI.color = Color.white;
                }
            }
            l.GapLine();
            l.Label(CompSensorVisor.Report(ship.map));
        }
    }

    public class ITab_ShipCombat : ITab_ShipPanel
    {
        public ITab_ShipCombat()
        {
            labelKey = "Rimverse_TabCombat";
        }

        protected override void Fill(Listing_Standard l, RimverseShip ship)
        {
            l.Label("Rimverse_MeterIntegrity".Translate() + ": " + ship.Integrity.ToStringPercent() + " (" + ship.hullCurrent.ToString("0") + ")");
            l.Label("Rimverse_PanelWeapons".Translate(ship.CountRole(ShipPartRole.Weapon, true), ship.CountRole(ShipPartRole.Weapon)));
            l.Label("Rimverse_PanelShields".Translate(ship.CountRole(ShipPartRole.Shield, true)));
            ShipCrewUtility.PilotAndCopilot(ship, out Pawn pilot, out Pawn _);
            l.Label("Rimverse_ShipDodge".Translate(ShipCrewUtility.Dodge(ship, pilot).ToStringPercent()));
            l.Label("Rimverse_ShipCrew".Translate(ship.crewCount));
            l.Label("Rimverse_PanelHangar".Translate(ship.CountRole(ShipPartRole.Hangar)));
            l.GapLine();
            MapComponent_ShipCombat combat = MapComponent_ShipCombat.For(ship.map);
            ShipEncounter e = combat?.EncounterOf(ship);
            if (e == null)
            {
                l.Label("Rimverse_PanelNoCombat".Translate());
                return;
            }
            l.Label("Rimverse_PanelEnemy".Translate(e.enemyFaction?.Name ?? "?"));
            l.Label("Rimverse_PanelBand".Translate(("Rimverse_Band_" + e.band).Translate(), e.bandProgress.ToStringPercent()));
            l.Label("Rimverse_PanelOrders".Translate(("Rimverse_Order_" + e.playerOrder).Translate(), ("Rimverse_Order_" + e.enemyOrder).Translate()));
            l.Label("Rimverse_PanelFlee".Translate(e.playerFlee.ToStringPercent(), e.enemyFlee.ToStringPercent()));
            l.Label("Rimverse_PanelDuration".Translate((Find.TickManager.TicksGame - e.startTick).ToStringTicksToPeriod()));
        }
    }
}
