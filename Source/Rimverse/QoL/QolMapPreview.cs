using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public static class QolMapPreview
    {
        public const int Size = 96;
        private static Texture2D tex;
        private static int texTile = -1;

        private static float Mountain(Hilliness h)
        {
            switch (h)
            {
                case Hilliness.SmallHills: return 0.12f;
                case Hilliness.LargeHills: return 0.28f;
                case Hilliness.Mountainous: return 0.5f;
                case Hilliness.Impassable: return 0.8f;
                default: return 0f;
            }
        }

        private static Color Soil(SurfaceTile t)
        {
            float wet = Mathf.Clamp01(t.rainfall / 2000f);
            float cold = Mathf.Clamp01((10f - t.temperature) / 40f);
            Color dry = new Color(0.78f, 0.68f, 0.45f);
            Color green = new Color(0.33f, 0.52f, 0.25f);
            Color snow = new Color(0.9f, 0.92f, 0.95f);
            return Color.Lerp(Color.Lerp(dry, green, wet), snow, cold * cold);
        }

        public static Texture2D For(PlanetTile tile)
        {
            if (!tile.Valid) return null;
            if (tex != null && texTile == tile.tileId) return tex;
            SurfaceTile t = Find.WorldGrid[tile.tileId];
            if (t == null) return null;
            if (tex == null) tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            texTile = tile.tileId;
            float seed = tile.tileId * 0.137f;
            float mountain = Mountain(t.hilliness);
            Rot4 coast = Find.World.CoastDirectionAt(tile);
            bool river = t.Rivers != null && t.Rivers.Count > 0;
            bool road = t.Roads != null && t.Roads.Count > 0;
            Color soil = Soil(t);
            Color rock = new Color(0.42f, 0.41f, 0.4f);
            Color water = new Color(0.22f, 0.4f, 0.62f);
            Color tree = Color.Lerp(soil, new Color(0.15f, 0.32f, 0.12f), 0.6f);
            float trees = Mathf.Clamp01(t.PrimaryBiome?.TreeDensity ?? 0f);
            for (int x = 0; x < Size; x++)
            {
                for (int y = 0; y < Size; y++)
                {
                    float nx = x / (float)Size, ny = y / (float)Size;
                    float n = Mathf.PerlinNoise(seed + nx * 3.2f, seed * 1.7f + ny * 3.2f) * 0.7f + Mathf.PerlinNoise(seed + nx * 9f, seed + ny * 9f) * 0.3f;
                    Color c = soil;
                    if (mountain > 0f && n > 1f - mountain) c = rock;
                    else if (trees > 0f && Mathf.PerlinNoise(seed * 3f + nx * 20f, ny * 20f) < trees * 0.6f) c = tree;
                    float edge = coast == Rot4.North ? ny : coast == Rot4.South ? 1f - ny : coast == Rot4.East ? nx : coast == Rot4.West ? 1f - nx : 0f;
                    if (coast != Rot4.Invalid && edge > 0.82f + 0.05f * Mathf.PerlinNoise(seed + nx * 6f, seed + ny * 6f)) c = water;
                    if (river)
                    {
                        float line = 0.5f + 0.18f * (Mathf.PerlinNoise(seed * 2f, ny * 2.5f) - 0.5f) * 2f;
                        if (Mathf.Abs(nx - line) < 0.025f) c = water;
                    }
                    if (road)
                    {
                        float line = 0.35f + 0.1f * (Mathf.PerlinNoise(nx * 2f, seed * 2f) - 0.5f);
                        if (Mathf.Abs(ny - line) < 0.012f && c != water) c = new Color(0.45f, 0.35f, 0.25f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        public static void Draw(Rect r, PlanetTile tile)
        {
            Texture2D t = For(tile);
            if (t == null) return;
            Widgets.DrawBoxSolid(r.ExpandedBy(2f), Color.black);
            GUI.DrawTexture(r, t);
            SurfaceTile s = Find.WorldGrid[tile.tileId];
            string rocks = string.Join(", ", Find.World.NaturalRockTypesIn(tile).Select(d => d.label));
            Text.Font = GameFont.Tiny;
            Widgets.Label(new Rect(r.x, r.yMax + 4f, r.width + 160f, 40f), "Rimverse_MapPreviewInfo".Translate(s.PrimaryBiome?.label ?? "?", s.hilliness.GetLabel(), rocks));
            Text.Font = GameFont.Small;
        }
    }

    public class Window_MapPreview : Window
    {
        public Window_MapPreview()
        {
            doCloseX = true;
            draggable = true;
            preventCameraMotion = false;
            absorbInputAroundWindow = false;
            closeOnClickedOutside = false;
        }

        public override Vector2 InitialSize => new Vector2(300f, 360f);

        protected override void SetInitialSizeAndPosition()
        {
            windowRect = new Rect(UI.screenWidth - InitialSize.x - 20f, 80f, InitialSize.x, InitialSize.y);
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 30f), "Rimverse_MapPreviewTitle".Translate());
            Text.Font = GameFont.Small;
            PlanetTile tile = Find.WorldSelector.SelectedTile;
            if (!tile.Valid || tile.Layer != Find.WorldGrid.Surface)
            {
                Widgets.Label(new Rect(inRect.x, inRect.y + 36f, inRect.width, 60f), "Rimverse_MapPreviewNone".Translate());
                return;
            }
            QolMapPreview.Draw(new Rect(inRect.x + 4f, inRect.y + 36f, 240f, 240f), tile);
        }
    }

    [HarmonyPatch(typeof(Page_SelectStartingSite), nameof(Page_SelectStartingSite.ExtraOnGUI))]
    public static class Patch_QolMapPreviewButton
    {
        public static void Postfix()
        {
            if (!QolFeatures.IsEnabled("Rimverse_Qol_MapPreview") || Find.WindowStack.IsOpen<Window_MapPreview>()) return;
            if (Widgets.ButtonText(new Rect(20f, 76f, 180f, 32f), "Rimverse_MapPreviewButton".Translate())) Find.WindowStack.Add(new Window_MapPreview());
        }
    }
}
