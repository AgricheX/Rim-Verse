using HarmonyLib;
using RimWorld;
using Verse;

namespace Rimverse
{
    public static class ShipBorn
    {
        public static bool AboardShip(Map map, IntVec3 cell)
        {
            if (map == null) return false;
            if (SpaceMapUtility.IsSpace(map)) return true;
            MapComponent_RimverseShips comp = map.GetComponent<MapComponent_RimverseShips>();
            return comp != null && cell.IsValid && comp.ShipAt(cell) != null;
        }

        public static void TryMark(Pawn baby)
        {
            if (baby == null || CatalogDefOf.Rimverse_ShipBorn == null || !baby.RaceProps.Humanlike) return;
            if (!AboardShip(baby.MapHeld, baby.PositionHeld)) return;
            if (baby.health.hediffSet.HasHediff(CatalogDefOf.Rimverse_ShipBorn)) return;
            baby.health.AddHediff(CatalogDefOf.Rimverse_ShipBorn);
        }
    }

    [HarmonyPatch(typeof(PregnancyUtility), nameof(PregnancyUtility.ApplyBirthOutcome))]
    public static class Patch_ShipBornBaby
    {
        public static void Postfix(Thing __result)
        {
            if (__result is Pawn baby) ShipBorn.TryMark(baby);
        }
    }
}
