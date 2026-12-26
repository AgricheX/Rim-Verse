using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Rimverse
{
    public class CompProperties_ShipHelm : CompProperties
    {
        public CompProperties_ShipHelm()
        {
            compClass = typeof(CompShipHelm);
        }
    }

    public class CompShipHelm : ThingComp
    {
        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            if (parent.Map?.Parent is RimverseShip ship)
            {
                foreach (Gizmo gizmo in ship.VoyageGizmos())
                {
                    yield return gizmo;
                }
            }
        }

        public override string CompInspectStringExtra()
        {
            return parent.Map?.Parent is RimverseShip ship ? ship.VoyageStatus() : null;
        }
    }
}
