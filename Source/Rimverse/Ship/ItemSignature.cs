using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Rimverse
{
    public class SignatureExtension : DefModExtension
    {
        public float signature;
    }

    public static class ItemSignature
    {
        public const float Cap = 0.25f;

        public static float Of(Thing t)
        {
            ThingDef d = t.def;
            SignatureExtension ext = d.GetModExtension<SignatureExtension>();
            if (ext != null) return ext.signature * (d.stackLimit > 1 ? t.stackCount / (float)d.stackLimit : 1f);
            float s = 0f;
            if (d.techLevel == TechLevel.Archotech) s += 0.03f;
            if (d.HasComp(typeof(CompExplosive)) || d.projectileWhenLoaded != null && d.projectileWhenLoaded.projectile?.explosionRadius > 2f) s += 0.002f;
            if (d.IsWeapon && d.techLevel >= TechLevel.Spacer) s += 0.001f;
            float value = d.BaseMarketValue * t.stackCount;
            if (value >= 2000f) s += 0.002f * (value / 2000f);
            return s;
        }

        public static float ForShip(Map map, RimverseShip ship)
        {
            float total = 0f;
            List<Thing> items = map.listerThings.ThingsInGroup(ThingRequestGroup.HaulableEver);
            for (int i = 0; i < items.Count; i++)
            {
                Thing t = items[i];
                if (!t.Spawned || !ship.cells.Contains(t.Position)) continue;
                total += Of(t);
                if (total >= Cap) return Cap;
            }
            return total;
        }
    }
}
