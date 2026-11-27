using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public class GameComponent_QolStorage : GameComponent
    {
        public const int DefaultRank = 3;
        public Dictionary<string, int> ranks = new Dictionary<string, int>();
        public List<string> spread = new List<string>();

        public GameComponent_QolStorage(Game game)
        {
        }

        public static GameComponent_QolStorage Instance => Current.Game?.GetComponent<GameComponent_QolStorage>();

        public static string Key(ISlotGroupParent p) => (p as ILoadReferenceable)?.GetUniqueLoadID();

        public int Rank(ISlotGroupParent p)
        {
            string k = Key(p);
            return k != null && ranks.TryGetValue(k, out int r) ? r : DefaultRank;
        }

        public void CycleRank(ISlotGroupParent p)
        {
            string k = Key(p);
            if (k == null) return;
            int r = Rank(p) % 5 + 1;
            if (r == DefaultRank) ranks.Remove(k);
            else ranks[k] = r;
        }

        public bool Spreads(ISlotGroupParent p)
        {
            string k = Key(p);
            return k != null && spread.Contains(k);
        }

        public void ToggleSpread(ISlotGroupParent p)
        {
            string k = Key(p);
            if (k == null) return;
            if (!spread.Remove(k)) spread.Add(k);
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref ranks, "ranks", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref spread, "spread", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (ranks == null) ranks = new Dictionary<string, int>();
                if (spread == null) spread = new List<string>();
            }
        }
    }

    public static class QolStorage
    {
        public static IEnumerable<Gizmo> Gizmos(ISlotGroupParent parent, Map map)
        {
            GameComponent_QolStorage gc = GameComponent_QolStorage.Instance;
            if (gc == null || parent == null) yield break;
            if (QolFeatures.IsEnabled("Rimverse_Qol_ItemPicker"))
            {
                yield return new Command_Action
                {
                    defaultLabel = "Rimverse_CmdItemPicker".Translate(),
                    defaultDesc = "Rimverse_CmdItemPickerDesc".Translate(),
                    icon = TexCommand.SelectShelf,
                    action = () => Find.WindowStack.Add(new Window_ItemPicker(parent.GetStoreSettings(), map))
                };
            }
            if (QolFeatures.IsEnabled("Rimverse_Qol_StockpileRank"))
            {
                yield return new Command_Action
                {
                    defaultLabel = "Rimverse_CmdStockRank".Translate(gc.Rank(parent)),
                    defaultDesc = "Rimverse_CmdStockRankDesc".Translate(),
                    icon = TexCommand.ForbidOff,
                    action = () => gc.CycleRank(parent)
                };
            }
            if (QolFeatures.IsEnabled("Rimverse_Qol_EvenStorage"))
            {
                yield return new Command_Toggle
                {
                    defaultLabel = "Rimverse_CmdSpread".Translate(),
                    defaultDesc = "Rimverse_CmdSpreadDesc".Translate(),
                    icon = TexCommand.SelectShelf,
                    isActive = () => gc.Spreads(parent),
                    toggleAction = () => gc.ToggleSpread(parent)
                };
            }
        }

        public static IntVec3 SpreadCell(Thing t, Pawn carrier, Map map, SlotGroup group, IntVec3 fallback)
        {
            IntVec3 best = fallback;
            int bestCount = int.MaxValue;
            float bestDist = float.MaxValue;
            IntVec3 from = t.SpawnedOrAnyParentSpawned ? t.PositionHeld : carrier?.PositionHeld ?? fallback;
            List<IntVec3> cells = group.CellsList;
            for (int i = 0; i < cells.Count; i++)
            {
                IntVec3 c = cells[i];
                if (!StoreUtility.IsGoodStoreCell(c, map, t, carrier, carrier?.Faction ?? Faction.OfPlayer)) continue;
                int n = 0;
                List<Thing> here = map.thingGrid.ThingsListAtFast(c);
                for (int j = 0; j < here.Count; j++) if (here[j].def == t.def) n += here[j].stackCount;
                float d = (from - c).LengthHorizontalSquared;
                if (n < bestCount || n == bestCount && d < bestDist)
                {
                    best = c;
                    bestCount = n;
                    bestDist = d;
                }
            }
            return best;
        }
    }

    [HarmonyPatch(typeof(StoreUtility), nameof(StoreUtility.TryFindBestBetterStoreCellFor))]
    public static class Patch_QolStockpileRank
    {
        public static void Postfix(Thing t, Pawn carrier, Map map, Faction faction, ref IntVec3 foundCell, ref bool __result)
        {
            if (!__result || map == null) return;
            GameComponent_QolStorage gc = GameComponent_QolStorage.Instance;
            if (gc == null || gc.ranks.Count == 0 && gc.spread.Count == 0) return;
            SlotGroup found = foundCell.GetSlotGroup(map);
            if (found == null) return;
            if (gc.ranks.Count > 0 && QolFeatures.IsEnabled("Rimverse_Qol_StockpileRank"))
            {
                int rank = gc.Rank(found.parent);
                StoragePriority pr = found.Settings.Priority;
                foreach (SlotGroup g in map.haulDestinationManager.AllGroupsListInPriorityOrder.Where(x => x != found && x.Settings.Priority == pr && gc.Rank(x.parent) < rank).OrderBy(x => gc.Rank(x.parent)))
                {
                    if (g.parent is Thing th && th.Faction != faction) continue;
                    if (!g.parent.HaulDestinationEnabled) continue;
                    if (StoreUtility.TryFindBestBetterStoreCellForIn(t, carrier, map, StoragePriority.Unstored, faction, g, out IntVec3 cell))
                    {
                        foundCell = cell;
                        found = g;
                        break;
                    }
                }
            }
            if (gc.spread.Count > 0 && QolFeatures.IsEnabled("Rimverse_Qol_EvenStorage") && gc.Spreads(found.parent)) foundCell = QolStorage.SpreadCell(t, carrier, map, found, foundCell);
        }
    }

    [HarmonyPatch(typeof(Zone_Stockpile), nameof(Zone_Stockpile.GetGizmos))]
    public static class Patch_QolStorageZoneGizmos
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Zone_Stockpile __instance)
        {
            foreach (Gizmo g in values) yield return g;
            foreach (Gizmo g in QolStorage.Gizmos(__instance, __instance.Map)) yield return g;
        }
    }

    [HarmonyPatch(typeof(Building_Storage), nameof(Building_Storage.GetGizmos))]
    public static class Patch_QolStorageBuildingGizmos
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> values, Building_Storage __instance)
        {
            foreach (Gizmo g in values) yield return g;
            if (__instance.Faction != Faction.OfPlayer) yield break;
            foreach (Gizmo g in QolStorage.Gizmos(__instance, __instance.Map)) yield return g;
        }
    }

    public class Window_ItemPicker : Window
    {
        private readonly StorageSettings settings;
        private readonly Map map;
        private readonly QuickSearchWidget search = new QuickSearchWidget();
        private bool onlyOnMap = true;
        private Vector2 scroll;
        private List<ThingDef> cache;
        private bool cacheOnMap;

        public Window_ItemPicker(StorageSettings settings, Map map)
        {
            this.settings = settings;
            this.map = map;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => new Vector2(460f, 620f);

        private List<ThingDef> Defs()
        {
            if (cache != null && cacheOnMap == onlyOnMap) return cache;
            cacheOnMap = onlyOnMap;
            IEnumerable<ThingDef> src;
            if (onlyOnMap && map != null) src = map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver).Select(x => x.def).Distinct();
            else src = DefDatabase<ThingDef>.AllDefsListForReading.Where(d => d.EverStorable(false));
            ThingFilter parent = settings.owner?.GetParentStoreSettings()?.filter;
            cache = src.Where(d => settings.filter != null && (parent == null || parent.Allows(d))).OrderBy(d => d.label).ToList();
            return cache;
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "Rimverse_ItemPickerTitle".Translate());
            Text.Font = GameFont.Small;
            search.OnGUI(new Rect(inRect.x, inRect.y + 36f, inRect.width, 24f));
            Rect opt = new Rect(inRect.x, inRect.y + 64f, inRect.width, 24f);
            bool before = onlyOnMap;
            Widgets.CheckboxLabeled(opt, "Rimverse_ItemPickerOnMap".Translate(), ref onlyOnMap);
            if (before != onlyOnMap) cache = null;
            List<ThingDef> list = Defs().Where(d => search.filter.Matches(d.label)).ToList();
            Rect buttons = new Rect(inRect.x, inRect.y + 92f, inRect.width, 28f);
            if (Widgets.ButtonText(buttons.LeftPart(0.32f), "Rimverse_ItemPickerAll".Translate())) foreach (ThingDef d in list) settings.filter.SetAllow(d, true);
            if (Widgets.ButtonText(new Rect(buttons.x + buttons.width * 0.34f, buttons.y, buttons.width * 0.32f, buttons.height), "Rimverse_ItemPickerNone".Translate())) foreach (ThingDef d in list) settings.filter.SetAllow(d, false);
            if (Widgets.ButtonText(buttons.RightPart(0.32f), "Rimverse_ItemPickerOnly".Translate()))
            {
                settings.filter.SetDisallowAll();
                foreach (ThingDef d in list) settings.filter.SetAllow(d, true);
            }
            Rect outer = new Rect(inRect.x, inRect.y + 126f, inRect.width, inRect.height - 126f);
            Rect view = new Rect(0f, 0f, outer.width - 16f, list.Count * 26f);
            Widgets.BeginScrollView(outer, ref scroll, view);
            for (int i = 0; i < list.Count; i++)
            {
                ThingDef d = list[i];
                Rect row = new Rect(0f, i * 26f, view.width, 24f);
                if (row.yMax < scroll.y || row.y > scroll.y + outer.height) continue;
                Widgets.DefIcon(new Rect(row.x, row.y, 24f, 24f), d);
                bool allow = settings.filter.Allows(d);
                bool now = allow;
                Widgets.CheckboxLabeled(new Rect(row.x + 30f, row.y, row.width - 30f, 24f), d.LabelCap, ref now);
                if (now != allow) settings.filter.SetAllow(d, now);
            }
            Widgets.EndScrollView();
        }
    }
}
