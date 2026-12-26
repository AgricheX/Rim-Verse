using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Rimverse.Testing;
using Rimverse.Travel;
using Verse;
using Vehicles;

namespace Rimverse
{
    public enum VoyagePhase
    {
        None,
        Charging,
        Void
    }

    public class RimverseShip : SpaceMapParent
    {
        public const string VoidSystemDefName = "RV_InterstellarVoid";

        private const int RetryTicks = 2500;

        public VoyagePhase phase;
        public int phaseEndTick;
        public bool throughVoid;
        public float voidDays;
        public VoyageStop destination;
        public VoyageStop home;
        public List<VoyageStop> visited = new List<VoyageStop>();

        private bool moving;

        public override bool GravShipCanLandOn => false;

        public bool Busy => moving || phase != VoyagePhase.None;

        public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
        {
            alsoRemoveWorldObject = false;
            return false;
        }

        public override IEnumerable<IncidentTargetTagDef> IncidentTargetTags()
        {
            return phase == VoyagePhase.Void ? Enumerable.Empty<IncidentTargetTagDef>() : base.IncidentTargetTags();
        }

        protected override void Tick()
        {
            base.Tick();
            if (phase != VoyagePhase.None && !moving && Find.TickManager.TicksGame >= phaseEndTick)
            {
                Advance();
            }
        }

        public AcceptanceReport CanTravel()
        {
            if (!HasMap)
            {
                return "Rimverse_NoShipMap".Translate();
            }
            if (!Map.listerBuildings.ColonistsHaveBuilding(RimverseDefOf.RV_CommandBridge))
            {
                return "Rimverse_NoBridge".Translate();
            }
            if (!Map.listerBuildings.AllBuildingsColonistOfDef(RimverseDefOf.RV_WarpDrive).Any(drive => drive.GetComp<CompPowerTrader>()?.PowerOn ?? true))
            {
                return "Rimverse_NoPoweredDrive".Translate();
            }
            if (Map.mapPawns.FreeColonistsSpawnedCount == 0)
            {
                return "Rimverse_NobodyAboard".Translate();
            }
            if (ShuttleTraffic.AnyInFlight())
            {
                return "Rimverse_ShuttleInFlight".Translate();
            }
            return true;
        }

        public AcceptanceReport BeginVoyage(VoyageStop stop, int chargeTicks, bool slow, float days)
        {
            if (Busy)
            {
                return "Rimverse_AlreadyTravelling".Translate();
            }
            AcceptanceReport report = CanTravel();
            if (!report.Accepted)
            {
                return report;
            }
            if (FrameworkLink.StopAt(Tile)?.systemDefName == stop.systemDefName)
            {
                return "Rimverse_AlreadyThere".Translate();
            }
            destination = stop;
            throughVoid = slow;
            voidDays = days;
            phase = VoyagePhase.Charging;
            phaseEndTick = Find.TickManager.TicksGame + chargeTicks;
            Messages.Message("Rimverse_ChargingStarted".Translate(stop.label, chargeTicks.ToStringTicksToPeriod()), new LookTargets(this), MessageTypeDefOf.NeutralEvent, false);
            return true;
        }

        public void CancelCharging()
        {
            if (phase == VoyagePhase.Charging && !moving)
            {
                EndVoyage();
            }
        }

        private void EndVoyage()
        {
            phase = VoyagePhase.None;
            destination = null;
            throughVoid = false;
        }

        private void Advance()
        {
            AcceptanceReport report = CanTravel();
            if (!report.Accepted)
            {
                phaseEndTick = Find.TickManager.TicksGame + RetryTicks;
                Messages.Message("Rimverse_JumpDelayed".Translate(report.Reason), new LookTargets(this), MessageTypeDefOf.NegativeEvent, false);
                return;
            }
            moving = true;
            bool enteringVoid = phase == VoyagePhase.Charging && throughVoid;
            VoyageStop next = enteringVoid ? new VoyageStop { systemDefName = VoidSystemDefName, label = "Rimverse_VoidLabel".Translate() } : destination;
            FrameworkLink.Travel(this, next, (arrived, reason) => Finished(next, enteringVoid, arrived, reason));
        }

        private void Finished(VoyageStop stop, bool enteringVoid, bool arrived, string reason)
        {
            moving = false;
            if (!arrived)
            {
                if (phase == VoyagePhase.Void)
                {
                    phaseEndTick = Find.TickManager.TicksGame + RetryTicks;
                }
                else
                {
                    EndVoyage();
                }
                Find.LetterStack.ReceiveLetter("Rimverse_JumpFailedLabel".Translate(), "Rimverse_JumpFailedText".Translate(stop.label, reason), LetterDefOf.NegativeEvent, this);
                return;
            }
            if (enteringVoid)
            {
                phase = VoyagePhase.Void;
                int duration = (int)(voidDays * GenDate.TicksPerDay);
                phaseEndTick = Find.TickManager.TicksGame + duration;
                Find.LetterStack.ReceiveLetter("Rimverse_VoidEnteredLabel".Translate(), "Rimverse_VoidEnteredText".Translate(destination.label, duration.ToStringTicksToPeriod()), LetterDefOf.NeutralEvent, this);
                return;
            }
            Remember(stop);
            EndVoyage();
            Find.LetterStack.ReceiveLetter("Rimverse_ArrivedLabel".Translate(stop.label), "Rimverse_ArrivedText".Translate(stop.label), LetterDefOf.PositiveEvent, this);
        }

        public void Remember(VoyageStop stop)
        {
            if (!visited.Any(known => known.systemDefName == stop.systemDefName))
            {
                visited.Add(stop);
            }
        }

        public string VoyageStatus()
        {
            int left = System.Math.Max(0, phaseEndTick - Find.TickManager.TicksGame);
            switch (phase)
            {
                case VoyagePhase.Charging:
                    return "Rimverse_StatusCharging".Translate(destination.label, left.ToStringTicksToPeriod());
                case VoyagePhase.Void:
                    return "Rimverse_StatusVoid".Translate(destination.label, left.ToStringTicksToPeriod());
                default:
                    return "Rimverse_StatusOrbit".Translate(FrameworkLink.StopAt(Tile)?.label ?? "?");
            }
        }

        public IEnumerable<Gizmo> VoyageGizmos()
        {
            yield return new Command_Action
            {
                defaultLabel = "Rimverse_CommandNavigation".Translate(),
                defaultDesc = "Rimverse_CommandNavigationDesc".Translate(),
                icon = RimverseTextures.ShipPanel,
                action = StageTests.OpenWindow
            };
            if (phase == VoyagePhase.Charging)
            {
                yield return new Command_Action
                {
                    defaultLabel = "Rimverse_CommandCancelJump".Translate(),
                    defaultDesc = "Rimverse_CommandCancelJumpDesc".Translate(),
                    icon = RimverseTextures.Warp,
                    action = CancelCharging
                };
            }
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }
            foreach (Gizmo gizmo in VoyageGizmos())
            {
                yield return gizmo;
            }
        }

        public override string GetInspectString()
        {
            string text = base.GetInspectString();
            return text.NullOrEmpty() ? VoyageStatus() : text + "\n" + VoyageStatus();
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref phase, "phase", VoyagePhase.None);
            Scribe_Values.Look(ref phaseEndTick, "phaseEndTick", 0);
            Scribe_Values.Look(ref throughVoid, "throughVoid", false);
            Scribe_Values.Look(ref voidDays, "voidDays", 0f);
            Scribe_Deep.Look(ref destination, "destination");
            Scribe_Deep.Look(ref home, "home");
            Scribe_Collections.Look(ref visited, "visited", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                visited ??= new List<VoyageStop>();
                visited.RemoveAll(stop => stop == null);
                if (phase != VoyagePhase.None && destination == null)
                {
                    EndVoyage();
                }
            }
        }
    }
}
