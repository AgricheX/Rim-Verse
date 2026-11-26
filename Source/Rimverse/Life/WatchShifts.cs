using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Rimverse
{
    public class MapComponent_WatchShifts : MapComponent
    {
        public bool enabled;
        public Dictionary<int, int> shiftOf = new Dictionary<int, int>();

        public MapComponent_WatchShifts(Map map) : base(map)
        {
        }

        public static MapComponent_WatchShifts For(Map map) => map?.GetComponent<MapComponent_WatchShifts>();

        public int ShiftOf(Pawn p) => shiftOf.TryGetValue(p.thingIDNumber, out int s) ? s : -1;

        private static bool Asleep(int shift, int hour) => shift == 0 ? hour >= 22 || hour < 6 : hour >= 10 && hour < 18;

        private static bool Joy(int shift, int hour) => shift == 0 ? hour >= 19 && hour < 22 : hour >= 7 && hour < 10;

        public static void Apply(Pawn p, int shift)
        {
            if (p.timetable == null) return;
            for (int h = 0; h < 24; h++)
            {
                TimeAssignmentDef d = Asleep(shift, h) ? TimeAssignmentDefOf.Sleep : Joy(shift, h) ? TimeAssignmentDefOf.Joy : TimeAssignmentDefOf.Work;
                p.timetable.SetAssignment(h, d);
            }
        }

        public static void Reset(Pawn p)
        {
            if (p.timetable == null) return;
            for (int h = 0; h < 24; h++) p.timetable.SetAssignment(h, h <= 5 || h >= 22 ? TimeAssignmentDefOf.Sleep : TimeAssignmentDefOf.Anything);
        }

        public void Toggle()
        {
            enabled = !enabled;
            List<Pawn> crew = map.mapPawns.FreeColonistsSpawned.Where(p => p.DevelopmentalStage.Adult()).OrderBy(p => p.thingIDNumber).ToList();
            if (enabled)
            {
                shiftOf.Clear();
                for (int i = 0; i < crew.Count; i++)
                {
                    shiftOf[crew[i].thingIDNumber] = i % 2;
                    Apply(crew[i], i % 2);
                }
                Messages.Message("Rimverse_MsgShiftsOn".Translate(crew.Count(p => ShiftOf(p) == 0), crew.Count(p => ShiftOf(p) == 1)), MessageTypeDefOf.NeutralEvent, false);
            }
            else
            {
                foreach (Pawn p in crew) if (shiftOf.ContainsKey(p.thingIDNumber)) Reset(p);
                shiftOf.Clear();
                Messages.Message("Rimverse_MsgShiftsOff".Translate(), MessageTypeDefOf.NeutralEvent, false);
            }
        }

        public void Swap(Pawn p)
        {
            int s = ShiftOf(p) == 0 ? 1 : 0;
            shiftOf[p.thingIDNumber] = s;
            Apply(p, s);
        }

        public override void MapComponentTick()
        {
            if (!enabled || Find.TickManager.TicksGame % 2500 != 1200) return;
            List<Pawn> crew = map.mapPawns.FreeColonistsSpawned.Where(p => p.DevelopmentalStage.Adult()).ToList();
            foreach (Pawn p in crew)
            {
                if (shiftOf.ContainsKey(p.thingIDNumber)) continue;
                int a = shiftOf.Values.Count(v => v == 0);
                int b = shiftOf.Values.Count(v => v == 1);
                int s = a <= b ? 0 : 1;
                shiftOf[p.thingIDNumber] = s;
                Apply(p, s);
            }
        }

        public bool AnyoneOnWatch() => map.mapPawns.FreeColonistsSpawned.Any(p => p.DevelopmentalStage.Adult() && p.Awake() && !p.Downed);

        public override void ExposeData()
        {
            Scribe_Values.Look(ref enabled, "enabled");
            Scribe_Collections.Look(ref shiftOf, "shiftOf", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && shiftOf == null) shiftOf = new Dictionary<int, int>();
        }
    }

    public static class WatchShifts
    {
        public static IEnumerable<Gizmo> Gizmos(RimverseShip ship)
        {
            MapComponent_WatchShifts c = MapComponent_WatchShifts.For(ship.map);
            if (c == null) yield break;
            yield return new Command_Toggle
            {
                defaultLabel = "Rimverse_CmdShifts".Translate(),
                defaultDesc = "Rimverse_CmdShiftsDesc".Translate(),
                icon = TexCommand.ForbidOff,
                isActive = () => c.enabled,
                toggleAction = c.Toggle
            };
        }
    }

    public class Alert_NoWatch : Alert_RimverseShip
    {
        public Alert_NoWatch()
        {
            defaultLabel = "Rimverse_AlertNoWatch".Translate();
            defaultPriority = AlertPriority.Medium;
        }

        protected override string ExplanationKey => "Rimverse_AlertNoWatchDesc";

        protected override bool Matches(RimverseShip ship)
        {
            if (!SpaceMapUtility.IsSpace(ship.map) || ship.crewCount < 2) return false;
            MapComponent_WatchShifts c = MapComponent_WatchShifts.For(ship.map);
            return c != null && !c.enabled && !c.AnyoneOnWatch();
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class Patch_WatchShiftGizmo
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Pawn __instance)
        {
            foreach (Gizmo g in values) yield return g;
            if (!__instance.IsColonistPlayerControlled || !__instance.Spawned) yield break;
            MapComponent_WatchShifts c = MapComponent_WatchShifts.For(__instance.Map);
            if (c == null || !c.enabled) yield break;
            int s = c.ShiftOf(__instance);
            if (s < 0) yield break;
            Pawn p = __instance;
            yield return new Command_Action
            {
                defaultLabel = ("Rimverse_CmdShift_" + s).Translate(),
                defaultDesc = "Rimverse_CmdShiftSwapDesc".Translate(),
                icon = TexCommand.ForbidOff,
                action = () => c.Swap(p)
            };
        }
    }
}
