using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Vehicles;

namespace Rimverse
{
    public class LandingSite : MapParent
    {
        private const int GraceTicks = GenDate.TicksPerHour * 2;

        public override bool ShouldRemoveMapNow(out bool alsoRemoveWorldObject)
        {
            alsoRemoveWorldObject = false;
            Map map = Map;
            if (Find.TickManager.TicksGame < creationGameTicks + GraceTicks || map.mapPawns.AnyPawnBlockingMapRemoval)
            {
                return false;
            }
            if (map.mapPawns.AllPawns.Any(pawn => pawn is VehiclePawn && pawn.Faction == Faction.OfPlayer))
            {
                return false;
            }
            if (ShuttleTraffic.AnySkyfallerOn(map) || ShuttleTraffic.AnyHeadedTo(this))
            {
                return false;
            }
            alsoRemoveWorldObject = true;
            return true;
        }
    }
}
