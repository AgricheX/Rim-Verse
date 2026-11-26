using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public class Window_LandingFilter : Window
    {
        private BiomeDef biome;
        private Hilliness? hills;
        private float minTemp = -10f;
        private float maxTemp = 30f;
        private bool coastal;
        private bool river;
        private bool road;
        private List<int> matches;
        private int index;

        public Window_LandingFilter()
        {
            doCloseX = true;
            draggable = true;
            preventCameraMotion = false;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
        }

        public override Vector2 InitialSize => new Vector2(380f, 420f);

        protected override void SetInitialSizeAndPosition()
        {
            windowRect = new Rect(20f, 80f, InitialSize.x, InitialSize.y);
        }

        private bool Matches(int id, SurfaceTile t)
        {
            if (t == null || t.WaterCovered) return false;
            if (biome != null && t.PrimaryBiome != biome) return false;
            if (hills.HasValue && t.hilliness != hills.Value) return false;
            if (t.temperature < minTemp || t.temperature > maxTemp) return false;
            if (river && (t.Rivers == null || t.Rivers.Count == 0)) return false;
            if (road && (t.Roads == null || t.Roads.Count == 0)) return false;
            if (coastal && Find.World.CoastDirectionAt(new PlanetTile(id, Find.WorldGrid.Surface)) == Rot4.Invalid) return false;
            return TileFinder.IsValidTileForNewSettlement(new PlanetTile(id, Find.WorldGrid.Surface));
        }

        private void Search()
        {
            matches = new List<int>();
            int n = Find.WorldGrid.TilesCount;
            for (int i = 0; i < n; i++) if (Matches(i, Find.WorldGrid[i])) matches.Add(i);
            matches.Shuffle();
            index = 0;
            Next();
        }

        private void Next()
        {
            if (matches == null || matches.Count == 0) return;
            PlanetTile tile = new PlanetTile(matches[index % matches.Count], Find.WorldGrid.Surface);
            index++;
            Find.WorldSelector.ClearSelection();
            Find.WorldSelector.SelectedTile = tile;
            Find.WorldCameraDriver.JumpTo(tile);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Listing_Standard l = new Listing_Standard();
            l.Begin(inRect);
            Text.Font = GameFont.Medium;
            l.Label("Rimverse_LandingFilterTitle".Translate());
            Text.Font = GameFont.Small;
            if (l.ButtonTextLabeled("Rimverse_LandingBiome".Translate(), biome?.LabelCap ?? "Rimverse_LandingAny".Translate()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption> { new FloatMenuOption("Rimverse_LandingAny".Translate(), () => biome = null) };
                foreach (BiomeDef b in DefDatabase<BiomeDef>.AllDefsListForReading.Where(b => b.canBuildBase && b.implemented).OrderBy(b => b.label)) opts.Add(new FloatMenuOption(b.LabelCap, () => biome = b));
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            if (l.ButtonTextLabeled("Rimverse_LandingHills".Translate(), hills.HasValue ? hills.Value.GetLabelCap() : "Rimverse_LandingAny".Translate().ToString()))
            {
                List<FloatMenuOption> opts = new List<FloatMenuOption> { new FloatMenuOption("Rimverse_LandingAny".Translate(), () => hills = null) };
                foreach (Hilliness h in new[] { Hilliness.Flat, Hilliness.SmallHills, Hilliness.LargeHills, Hilliness.Mountainous }) opts.Add(new FloatMenuOption(h.GetLabelCap(), () => hills = h));
                Find.WindowStack.Add(new FloatMenu(opts));
            }
            l.Label("Rimverse_LandingTemp".Translate(minTemp.ToStringTemperature("F0"), maxTemp.ToStringTemperature("F0")));
            minTemp = Mathf.Round(l.Slider(minTemp, -50f, 50f));
            maxTemp = Mathf.Max(minTemp, Mathf.Round(l.Slider(maxTemp, -50f, 50f)));
            l.CheckboxLabeled("Rimverse_LandingCoastal".Translate(), ref coastal);
            l.CheckboxLabeled("Rimverse_LandingRiver".Translate(), ref river);
            l.CheckboxLabeled("Rimverse_LandingRoad".Translate(), ref road);
            l.Gap();
            if (l.ButtonText("Rimverse_LandingSearch".Translate())) Search();
            if (matches != null)
            {
                l.Label("Rimverse_LandingFound".Translate(matches.Count));
                if (matches.Count > 0 && l.ButtonText("Rimverse_LandingNext".Translate())) Next();
            }
            l.End();
        }
    }

    [HarmonyPatch(typeof(Page_SelectStartingSite), nameof(Page_SelectStartingSite.ExtraOnGUI))]
    public static class Patch_QolLandingFilterButton
    {
        public static void Postfix()
        {
            if (!QolFeatures.IsEnabled("Rimverse_Qol_LandingFilter") || Find.WindowStack.IsOpen<Window_LandingFilter>()) return;
            if (Widgets.ButtonText(new Rect(20f, 40f, 180f, 32f), "Rimverse_LandingFilterButton".Translate())) Find.WindowStack.Add(new Window_LandingFilter());
        }
    }

    [HarmonyPatch(typeof(Widgets), nameof(Widgets.BeginScrollView))]
    public static class Patch_QolFastScroll
    {
        private static int lastFrame = -1;

        public static void Prefix()
        {
            Event e = Event.current;
            if (e == null || e.type != EventType.ScrollWheel || Time.frameCount == lastFrame) return;
            if (!QolFeatures.IsEnabled("Rimverse_Qol_FastScroll")) return;
            lastFrame = Time.frameCount;
            e.delta *= 2f;
        }
    }
}
