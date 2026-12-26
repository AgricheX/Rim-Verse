using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Rimverse
{
    [HarmonyPatch(typeof(GameEnder), nameof(GameEnder.CheckOrUpdateGameOver))]
    public static class Patch_GameEnder_ShuttleCrew
    {
        public static void Postfix(GameEnder __instance, ref int ___ticksToGameOver)
        {
            if (!__instance.gameEnding)
            {
                return;
            }
            foreach (ShuttleFlight flight in ShuttleTraffic.Flights)
            {
                if (flight.CarriesFreeColonist())
                {
                    __instance.gameEnding = false;
                    ___ticksToGameOver = -1;
                    return;
                }
            }
        }
    }

    [HarmonyPatch(typeof(PawnsFinder), nameof(PawnsFinder.AllCaravansAndTravellingTransporters_AliveOrDead), MethodType.Getter)]
    public static class Patch_PawnsFinder_ShuttleCrew
    {
        public static void Postfix(List<Pawn> __result)
        {
            if (Find.World == null)
            {
                return;
            }
            foreach (ShuttleFlight flight in ShuttleTraffic.Flights)
            {
                if (flight.Vehicle != null)
                {
                    __result.AddRange(flight.Vehicle.AllPawnsAboard);
                }
            }
        }
    }
}
