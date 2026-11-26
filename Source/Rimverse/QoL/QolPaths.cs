using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace Rimverse
{
    public static class QolPaths
    {
        public const int DirtyTerrainCost = 4;

        public static bool On => QolFeatures.IsEnabled("Rimverse_Qol_CleanPaths");
    }

    [HarmonyPatch(typeof(PathGrid), nameof(PathGrid.CalculatedCostAt))]
    public static class Patch_QolCleanPaths
    {
        public static void Postfix(PathGrid __instance, IntVec3 c, bool perceivedStatic, ref int __result)
        {
            if (!perceivedStatic || __result >= 10000 || __instance.def.flying) return;
            Map map = __instance.map;
            if (map == null || !map.IsPlayerHome || !QolPaths.On) return;
            Area_Home home = map.areaManager?.Home;
            if (home == null || !home[c]) return;
            TerrainDef t = map.terrainGrid.TerrainAt(c);
            if (t == null || t.IsFloor || t.generatedFilth == null) return;
            if (c.GetEdifice(map) != null) return;
            __result += QolPaths.DirtyTerrainCost;
        }
    }

    [HarmonyPatch(typeof(Area), "Set")]
    public static class Patch_QolCleanPathsHome
    {
        public static void Postfix(Area __instance, IntVec3 c)
        {
            if (!(__instance is Area_Home) || __instance.Map == null || !QolPaths.On) return;
            __instance.Map.pathing.RecalculatePerceivedPathCostAt(c);
        }
    }

    [HarmonyPatch(typeof(AlertsReadout), nameof(AlertsReadout.AlertsReadoutUpdate))]
    public static class Patch_QolLightAlerts
    {
        public static bool Prefix()
        {
            if (UnityEngine.Time.frameCount % 2 == 0) return true;
            return !QolFeatures.IsEnabled("Rimverse_Qol_LightAlerts");
        }
    }
}
