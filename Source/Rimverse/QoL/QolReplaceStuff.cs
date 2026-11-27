using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Rimverse
{
    public class PendingReplace : IExposable
    {
        public IntVec3 cell;
        public ThingDef def;
        public ThingDef stuff;
        public Rot4 rot;
        public int since;

        public void ExposeData()
        {
            Scribe_Values.Look(ref cell, "cell");
            Scribe_Defs.Look(ref def, "def");
            Scribe_Defs.Look(ref stuff, "stuff");
            Scribe_Values.Look(ref rot, "rot");
            Scribe_Values.Look(ref since, "since");
        }
    }

    public class MapComponent_QolReplace : MapComponent
    {
        public List<PendingReplace> pending = new List<PendingReplace>();

        public MapComponent_QolReplace(Map map) : base(map)
        {
        }

        public static MapComponent_QolReplace For(Map map) => map?.GetComponent<MapComponent_QolReplace>();

        public void Add(Building b, ThingDef stuff)
        {
            pending.RemoveAll(p => p.cell == b.Position);
            pending.Add(new PendingReplace { cell = b.Position, def = b.def, stuff = stuff, rot = b.Rotation, since = Find.TickManager.TicksGame });
            if (map.designationManager.DesignationOn(b, DesignationDefOf.Deconstruct) == null) map.designationManager.AddDesignation(new Designation(b, DesignationDefOf.Deconstruct));
        }

        public override void MapComponentTick()
        {
            if (pending.Count == 0 || Find.TickManager.TicksGame % 250 != 90) return;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                PendingReplace p = pending[i];
                Building still = p.cell.GetEdifice(map);
                if (still != null && still.def == p.def)
                {
                    if (map.designationManager.DesignationOn(still, DesignationDefOf.Deconstruct) == null) pending.RemoveAt(i);
                    continue;
                }
                if (GenConstruct.CanPlaceBlueprintAt(p.def, p.cell, p.rot, map, false, null, null, p.stuff).Accepted) GenConstruct.PlaceBlueprintForBuild(p.def, p.cell, map, p.rot, Faction.OfPlayer, p.stuff);
                pending.RemoveAt(i);
            }
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref pending, "pending", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && pending == null) pending = new List<PendingReplace>();
        }
    }

    public static class QolReplaceStuff
    {
        public static bool Risky(Building b)
        {
            Map map = b.Map;
            if (!SpaceMapUtility.IsSpace(map)) return false;
            if (HullUtility.IsHull(map, b.Position)) return true;
            return b.def.passability == Traversability.Impassable || b.def.IsDoor;
        }

        public static bool Allowed(Building b) => b != null && b.Spawned && b.Faction == Faction.OfPlayer && b.def.MadeFromStuff && b.def.blueprintDef != null && b.def.building != null && !b.def.IsFrame && b.def.designationCategory != null;

        public static void OpenMenu(List<Building> buildings)
        {
            Building first = buildings[0];
            Map map = first.Map;
            List<ThingDef> stuffs = GenStuff.AllowedStuffsFor(first.def).Where(s => s != first.Stuff && (DebugSettings.godMode || map.resourceCounter.GetCount(s) > 0 || s.IsStuff && map.listerThings.ThingsOfDef(s).Count > 0)).OrderBy(s => s.label).ToList();
            List<FloatMenuOption> opts = new List<FloatMenuOption>();
            foreach (ThingDef s in stuffs)
            {
                ThingDef stuff = s;
                opts.Add(new FloatMenuOption(s.LabelCap, () =>
                {
                    foreach (Building b in buildings)
                    {
                        if (!b.Spawned || b.def != first.def || b.Stuff == stuff) continue;
                        if (Risky(b))
                        {
                            Messages.Message("Rimverse_MsgReplaceRisky".Translate(b.LabelShort), b, MessageTypeDefOf.RejectInput, false);
                            continue;
                        }
                        MapComponent_QolReplace.For(b.Map)?.Add(b, stuff);
                    }
                }, s));
            }
            if (opts.Count == 0) opts.Add(new FloatMenuOption("Rimverse_ReplaceNoStuff".Translate(), null));
            Find.WindowStack.Add(new FloatMenu(opts));
        }
    }

    [HarmonyPatch(typeof(Building), nameof(Building.GetGizmos))]
    public static class Patch_QolReplaceStuffGizmo
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Building __instance)
        {
            foreach (Gizmo g in values) yield return g;
            if (!QolFeatures.IsEnabled("Rimverse_Qol_ReplaceStuff") || !QolReplaceStuff.Allowed(__instance)) yield break;
            Building b = __instance;
            yield return new Command_Action
            {
                defaultLabel = "Rimverse_CmdReplaceStuff".Translate(),
                defaultDesc = "Rimverse_CmdReplaceStuffDesc".Translate(),
                icon = b.def.uiIcon,
                action = () => QolReplaceStuff.OpenMenu(Find.Selector.SelectedObjects.OfType<Building>().Where(x => x.def == b.def).ToList())
            };
        }
    }
}
